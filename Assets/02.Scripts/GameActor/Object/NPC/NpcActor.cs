using System;
using UnityEngine;
using UPlayGround.Data.Actor;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;
using UPlayGround.Dialogue;
using UPlayGround.Manager;
using UPlayGround.MovementController;
using UPlayGround.Story;

namespace UPlayGround
{
    /// <summary>
    /// IInteractable을 구현한 NPC.
    /// 플레이어가 상호작용하면 DialogueManager에 대화를 시작시킵니다.
    /// StoryManager를 통한 트리거가 아니라 직접 대화하는 경우에 사용합니다.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    [RequireComponent(typeof(NpcMovementController))]
    public class NpcActor : GameActor, IInteractable, IDialogueStageActor, IDialogueMotionActor
    {
        [SerializeField] private NpcActorSO _data;

        private bool _isInteracting;
        private IDisposable _simulationLease;
        private IDisposable _dialogueRequest;
        private int _routinePauses;

        public event Action OnRoutineInterrupted;
        public bool IsRoutinePaused => _routinePauses > 0;
        /// <summary>액터 등록 뒤 연결되는 밀침 반응기도 표시 소비자가 조회할 수 있게 한다.</summary>
        public UPlayGround.Components.NpcBumpReceiver BumpReceiver { get; private set; }

        protected override void Awake()
        {
            base.Awake();
            HidePlayerModelEquipment();
            AttachBumpReceiver();
        }

        /// <summary>
        /// 전투 NPC가 아닌 마을 NPC에 데이터의 충돌 반응 프로필로 반응기를 붙인다.
        /// 프리팹에 데이터가 없는 NPC는 스폰 뒤 SetDefinition/SetNpcData로 데이터가 들어오므로 그때도 호출한다.
        /// </summary>
        private void AttachBumpReceiver()
        {
            if (HasActorType(ActorType.Combat))
                return;

            // 데이터가 있으면 그 프로필(비어 있으면 반응 없음), 데이터가 없는 씬 배치 NPC는 기본 프로필을 쓴다.
            bool hasData = _data != null;
            NpcBumpProfileSO profile = hasData ? _data.bumpProfile : NpcBumpProfileSO.LoadDefault();
            var receiver = GetComponent<UPlayGround.Components.NpcBumpReceiver>();
            BumpReceiver = receiver;
            if (profile == null)
            {
                receiver?.ClearFallbackProfile();
                return;
            }

            receiver ??= gameObject.AddComponent<UPlayGround.Components.NpcBumpReceiver>();
            BumpReceiver = receiver;
            receiver.SetProfile(profile, isFallbackProfile: !hasData);
        }

        private void HidePlayerModelEquipment()
        {
            if (CharacterType == CharacterActorType.None || HasActorType(ActorType.Combat))
                return;

            // NPC로 복제된 모델은 PlayerEquipment가 없으므로 기존 모델의 장비 루트 규약으로 정리한다.
            foreach (Transform child in GetComponentsInChildren<Transform>(true))
            {
                if (child == transform)
                    continue;

                if (child.name == "Weapon" || child.name == "Weapon_back" || child.name == "InteractionObject")
                    child.gameObject.SetActive(false);
            }
        }

        private void OnDisable() => OnRoutineInterrupted?.Invoke();

        /// <summary>서사 배치 복원 동안 일과 예약과 소품을 정리하고 재시작을 막는다.</summary>
        public IDisposable PauseRoutine()
        {
            _routinePauses++;
            OnRoutineInterrupted?.Invoke();
            return new ActorRuntimeLease(() => _routinePauses = Mathf.Max(0, _routinePauses - 1));
        }

        private int _dialogueStageHolds;
        private IDisposable _dialogueStageSimulationLease;
        private Transform _dialogueStageLookTarget;
        private UPlayGround.Gameplay.Tag.GameplayTag _dialogueMotionTag;

        /// <summary>대화 연출 홀드 중인지. 배회·Idle 상태가 Talk 상태로 넘어가는 조건이다.</summary>
        public bool IsDialogueStaged => _dialogueStageHolds > 0;

        /// <summary>Talk 상태가 바라볼 대상. 지정되지 않으면 플레이어를 본다.</summary>
        public Transform DialogueStageLookTarget => _dialogueStageLookTarget;

        public Transform DialogueStepTarget { get; private set; }
        public float DialogueStepSpeedMultiplier { get; private set; }
        public float DialogueStepStopDistance { get; private set; }
        public bool IsDialogueStepFacingMovement { get; private set; }

        /// <summary>대화 홀드 안에서만 지정한 지점까지 보행한다.</summary>
        public bool TryBeginDialogueStep(Transform target, float speedMultiplier, float stopDistance, bool faceMovement)
        {
            if (!IsDialogueStaged || target == null)
                return false;
            DialogueStepTarget = target;
            DialogueStepSpeedMultiplier = Mathf.Max(0.1f, speedMultiplier);
            DialogueStepStopDistance = Mathf.Max(0.1f, stopDistance);
            IsDialogueStepFacingMovement = faceMovement;
            return true;
        }

        /// <summary>도착이나 중단 시 대화 중 보행을 해제한다.</summary>
        public void StopDialogueStep() => DialogueStepTarget = null;

        // ── IInteractable ────────────────────────────────────────────

        public bool CanInteract()
            => !_isInteracting
               && !IsDialogueStaged
               && Svc.Dialogue?.IsDialogueActive != true
               && (_data?.dialogueGraph != null
                   || _data?.merchantCatalog != null
                   || FindEligibleStory() != null);

        public bool IsInteracting() => _isInteracting;

        public Transform GetInteractionTransform() => transform;

        public GameActor GetActor() => this;

        public string InteractionLabel => "대화하기";
        public InteractableActorSO GetData() => _data;

        public void Interact(GameActor interactor)
        {
            if (!CanInteract()) return;

            StoryEntrySO story = FindEligibleStory();

            _isInteracting = true;
            OnRoutineInterrupted?.Invoke();
            _simulationLease = ActorSvc.Simulation?.AcquireActiveLease(this, this, "NpcInteraction");
            if (story != null)
            {
                // 첫 노드에서 바로 끝나는 그래프도 종료를 놓치지 않도록 먼저 구독한다.
                Svc.Dialogue.OnDialogueChannelEnd += OnDialogueEnd;
                if (Svc.StoryFlow?.TryTriggerStory(story) == true)
                    return;
                Svc.Dialogue.OnDialogueChannelEnd -= OnDialogueEnd;
                FinishInteraction();
                return;
            }

            if (_data?.dialogueGraph != null)
            {
                _dialogueRequest = Svc.Dialogue?.TryStartDialogueTracked(
                    _data.dialogueGraph,
                    OnOwnDialogueCompleted,
                    this,
                    FinishInteraction);
                if (_dialogueRequest == null)
                    FinishInteraction();
                return;
            }

            if (!TryOpenMerchant())
                FinishInteraction();
        }

        public void StopInteract()
        {
            if (!_isInteracting) return;

            // 강제 종료 시 이벤트 정리
            _dialogueRequest?.Dispose();
            _dialogueRequest = null;
            Svc.Dialogue.OnDialogueChannelEnd -= OnDialogueEnd;
            if (Svc.Merchant != null)
            {
                Svc.Merchant.OnSessionClosed -= OnMerchantClosed;
                if (Svc.Merchant.ActiveCatalog == _data?.merchantCatalog)
                    Svc.Merchant.CloseMerchant();
            }
            _isInteracting = false;
            ReleaseSimulationLease();
        }

        // InteractionAnimEvent는 현재 NPC 대화에서 사용하지 않으므로 빈 구현
        public void OnAnimationEvent<TData>(InteractionAnimEvent animEvent, TData data)
            where TData : IEventData { }

        // ── IDialogueStageActor ──────────────────────────────────────

        public IDisposable BeginDialogueStage(Transform lookTarget)
        {
            _dialogueStageLookTarget = lookTarget;
            _dialogueStageHolds++;
            OnRoutineInterrupted?.Invoke();

            // 대화 상대가 시뮬레이션 컬링으로 멈추면 회전·모션이 끊기므로 홀드 동안 활성 상태를 보장한다.
            _dialogueStageSimulationLease ??=
                ActorSvc.Simulation?.AcquireActiveLease(this, this, "DialogueStage");

            // 실제 Talk 전환은 Idle/Wander 상태가 IsDialogueStaged를 폴링해 처리한다 —
            // 상호작용 경로(_isInteracting)와 같은 흐름을 쓰기 위해 여기서 상태를 직접 밀지 않는다.
            return new ActorRuntimeLease(ReleaseDialogueStage);
        }

        public void SetDialogueStageLookTarget(Transform lookTarget)
        {
            if (IsDialogueStaged)
                _dialogueStageLookTarget = lookTarget;
        }

        /// <summary>이번 라인의 대화 제스처. 무효면 Talk 상태가 기본 대화 모션으로 폴백한다.</summary>
        public UPlayGround.Gameplay.Tag.GameplayTag DialogueMotionTag => _dialogueMotionTag;

        public void SetDialogueMotion(UPlayGround.Gameplay.Tag.GameplayTag motionTag)
        {
            if (IsDialogueStaged)
                _dialogueMotionTag = motionTag;
        }

        private void ReleaseDialogueStage()
        {
            _dialogueStageHolds = Mathf.Max(0, _dialogueStageHolds - 1);
            if (IsDialogueStaged)
                return;

            _dialogueStageLookTarget = null;
            StopDialogueStep();
            _dialogueMotionTag = default;
            _dialogueStageSimulationLease?.Dispose();
            _dialogueStageSimulationLease = null;
        }

        // ── 내부 ────────────────────────────────────────────────────

        /// <summary>
        /// 담당 스토리 중 조건이 맞는 첫 항목. 없으면 null (기본 대화로 폴백).
        /// </summary>
        private StoryEntrySO FindEligibleStory()
        {
            StoryEntrySO[] entries = _data?.storyEntries;
            if (entries == null) return null;

            IStoryFlowService storyFlow = Svc.StoryFlow;
            if (storyFlow == null) return null;

            for (int i = 0; i < entries.Length; i++)
            {
                if (storyFlow.IsStoryEligible(entries[i]))
                    return entries[i];
            }

            return null;
        }

        private void OnDialogueEnd(DialogueChannel channel)
        {
            if (channel != DialogueChannel.Main)
                return;

            Svc.Dialogue.OnDialogueChannelEnd -= OnDialogueEnd;
            OnOwnDialogueCompleted();
        }

        private void OnOwnDialogueCompleted()
        {
            _dialogueRequest?.Dispose();
            _dialogueRequest = null;
            if (!TryOpenMerchant())
                FinishInteraction();
        }

        private bool TryOpenMerchant()
        {
            if (_data?.merchantCatalog == null || Svc.Merchant == null)
                return false;

            if (!Svc.Merchant.TryOpenMerchant(_data.merchantCatalog))
                return false;

            Svc.Merchant.OnSessionClosed -= OnMerchantClosed;
            Svc.Merchant.OnSessionClosed += OnMerchantClosed;
            return true;
        }

        private void OnMerchantClosed()
        {
            if (Svc.Merchant != null)
                Svc.Merchant.OnSessionClosed -= OnMerchantClosed;
            FinishInteraction();
        }

        private void FinishInteraction()
        {
            _dialogueRequest?.Dispose();
            _dialogueRequest = null;
            _isInteracting = false;
            ReleaseSimulationLease();
        }

        private void ReleaseSimulationLease()
        {
            _simulationLease?.Dispose();
            _simulationLease = null;
        }

        protected override void OnDestroy()
        {
            _dialogueRequest?.Dispose();
            _dialogueRequest = null;
            if (Svc.Dialogue != null)
                Svc.Dialogue.OnDialogueChannelEnd -= OnDialogueEnd;
            if (Svc.Merchant != null)
                Svc.Merchant.OnSessionClosed -= OnMerchantClosed;

            ReleaseSimulationLease();
            _dialogueStageHolds = 0;
            _dialogueStageSimulationLease?.Dispose();
            _dialogueStageSimulationLease = null;
            base.OnDestroy();
        }

        /// <summary>
        /// ActorDefinitionSO에 연결된 NPC 데이터를 적용한다.
        /// 씬 배치 NPC와 ActorSpawnManager 스폰 NPC가 동일한 데이터 흐름을 사용한다.
        /// </summary>
        public override void SetDefinition(ActorDefinitionSO definition)
        {
            base.SetDefinition(definition);

            if (definition?.npcData != null)
            {
                _data = definition.npcData;
                AttachBumpReceiver();
            }
        }

        /// <summary>
        /// 씬에 배치된 NPC를 지역 전용 대화 데이터로 재사용한다.
        /// 씬 파일을 직접 수정하지 못하는 런타임 지역 부트스트랩에서만 사용한다.
        /// </summary>
        public void SetNpcData(NpcActorSO data)
        {
            if (data == null)
                return;

            _data = data;
            AttachBumpReceiver();
        }

        private void OnValidate()
        {
            // 일반 NPC 기본값. 전투형이라면 인스펙터에서 Combat 플래그를 추가하세요.
            _actorType = ActorType.NPC | ActorType.Talkable;
        }
    }
}
