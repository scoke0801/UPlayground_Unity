using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UPlayGround.Data.Actor;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Event;
using UPlayGround.Dialogue;
using UPlayGround.Manager;
using UPlayGround.UI;

namespace UPlayGround.Gameplay.Encounter
{
    /// <summary>포획 연출과 실제 전투 액터를 교대하고, 구조한 인물을 기존 파티에 영입한다.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Collider))]
    public sealed class MimicRescueEncounter : MonoBehaviour, IInteractable
    {
        [SerializeField] private Animator _presentation;
        [SerializeField] private Renderer _captiveMimic;
        [SerializeField] private AnimationClip _struggle;
        [SerializeField] private AnimationClip _spit;
        [SerializeField] private AnimationClip _stunned;
        [SerializeField] private AnimationClip _recover;
        [SerializeField] private Collider _recruitInteraction;
        [SerializeField] private InteractableActorSO _talkInteractionData;
        [SerializeField] private DialogueGraphSO _recruitDialogue;
        [SerializeField] private GameObject _helpBubble;
        [Min(0.1f), SerializeField] private float _helpRadius = 14f;
        [SerializeField] private string _enemyActorId = "Mimic";
        [SerializeField] private CharacterActorType _companion = CharacterActorType.Lili;
        [SerializeField] private string _combatFlag = "river_basin.lili_rescue.combat";
        [SerializeField] private string _victoryFlag = "river_basin.lili_rescue.victory";
        [SerializeField] private string _joinedFlag = "river_basin.lili_rescue.joined";

        private enum Stage { Waiting, Captive, Releasing, Battle, Rescued, Recovering, Lowering, AwakeCompanion, Talking, Accepted, Finished }
        private Stage _stage;
        private IGlobalFlagService _flags;
        private IPartyService _party;
        private MonsterActor _enemy;
        private Collider _interactionCollider;
        private PlayableGraph _graph;
        private AnimationPlayableOutput _output;
        private AnimationClipPlayable _clip;
        private Camera _bubbleCamera;
        private bool _needsRestore;
        private bool _waitForReturn;
        private PlayerActor _interactor;
        private IDisposable _dialogueRequest;
        private RescueDialoguePartner _dialoguePartner;

        private void Awake() => _interactionCollider = GetComponent<Collider>();

        private void OnEnable()
        {
            if (_presentation == null || _captiveMimic == null || _struggle == null ||
                _spit == null || _stunned == null || _helpBubble == null || _recover == null ||
                _recruitInteraction == null || !_recruitInteraction.TryGetComponent(out _dialoguePartner) ||
                _talkInteractionData == null || _recruitDialogue == null)
            {
                Debug.LogError("구조 연출에 필요한 모델, 클립 또는 도움 말풍선이 없습니다.", this);
                _interactionCollider.enabled = false;
                return;
            }
            _presentation.gameObject.SetActive(false);
            _helpBubble.SetActive(false);
            _interactionCollider.enabled = false;
            _recruitInteraction.enabled = false;
            StartCoroutine(Run());
        }

        private IEnumerator Run()
        {
            while (!Services.TryGet(out _flags) || !Services.TryGet(out _party))
                yield return null;
            _flags.OnFlagsReloaded += RequestRestore;
            _needsRestore = true;
            var interval = new WaitForSeconds(0.1f);
            while (true)
            {
                if (_needsRestore)
                {
                    _needsRestore = false;
                    ClearEnemy();
                    Restore();
                }
                // 기존 슬롯 로드에서 플래그와 파티의 적용 순서가 달라도 최종 보유 상태에 맞춘다.
                if (_stage == Stage.Finished && !_party.IsCharacterUnlocked(_companion))
                {
                    if (_flags.GetFlag(_joinedFlag)) TryRecruit();
                    else Restore();
                }
                else if ((_stage is Stage.Captive or Stage.Releasing or Stage.Battle or Stage.Rescued or Stage.AwakeCompanion)
                         && _party.IsCharacterUnlocked(_companion))
                {
                    ClearEnemy();
                    Finish();
                }
                if (_stage == Stage.Captive)
                {
                    RefreshBubble();
                }
                else if (_stage == Stage.Releasing)
                {
                    if (_clip.GetTime() >= _spit.length) EnterBattle();
                    yield return null;
                    continue;
                }
                else if (_stage == Stage.Battle && _enemy == null)
                    TrySpawnEnemy();
                else if (_stage == Stage.Recovering || _stage == Stage.Talking)
                {
                    if (!IsPlayerAtCompanion()) StopInteract();
                    else if (_stage == Stage.Recovering && _clip.GetTime() >= _recover.length)
                    {
                        _clip.SetTime(_recover.length);
                        _clip.SetSpeed(0);
                        _graph.Evaluate(0f);
                        StartRecruitDialogue();
                    }
                    yield return null;
                    continue;
                }
                else if (_stage == Stage.Lowering && _clip.GetTime() <= 0)
                    EnterStunned(Stage.Rescued);
                else if (_stage == Stage.Accepted)
                    TryRecruit();
                yield return interval;
            }
        }

        private void RequestRestore()
        {
            _needsRestore = true;
            StopInteract();
        }

        private void Restore()
        {
            _recruitInteraction.enabled = false;
            if (_flags.GetFlag(_joinedFlag))
            {
                Finish();
                return;
            }
            if (_flags.GetFlag(_victoryFlag))
            {
                EnterStunned(Stage.Rescued);
                return;
            }
            if (_party.IsCharacterUnlocked(_companion))
            {
                Finish();
                return;
            }
            if (_flags.GetFlag(_combatFlag))
            {
                _waitForReturn = true;
                EnterBattle();
                return;
            }
            _stage = Stage.Captive;
            _interactionCollider.enabled = true;
            _captiveMimic.enabled = true;
            Play(_struggle);
        }

        public string InteractionLabel => _stage == Stage.Captive ? "구출하기" : "대화하기";

        public bool CanInteract() => isActiveAndEnabled && !_needsRestore &&
            (_stage == Stage.Captive || ((_stage is Stage.Rescued or Stage.AwakeCompanion) && Svc.Dialogue?.IsDialogueActive == false));
        public void Interact(GameActor interactor)
        {
            if (interactor is not PlayerActor player || !CanInteract()) return;
            if (_stage is Stage.Rescued or Stage.AwakeCompanion)
            {
                _interactor = player;
                if (!IsPlayerAtCompanion()) { _interactor = null; return; }
                if (_stage == Stage.AwakeCompanion)
                {
                    StartRecruitDialogue();
                    return;
                }
                _stage = Stage.Recovering;
                Play(_recover);
                return;
            }
            _stage = Stage.Releasing;
            _interactionCollider.enabled = false;
            _helpBubble.SetActive(false);
            _flags.SetFlag(_combatFlag, true);
            Play(_spit);
        }

        private bool AtCompanion => _stage is Stage.Rescued or Stage.Recovering or Stage.AwakeCompanion or Stage.Talking;
        public Transform GetInteractionTransform() => AtCompanion ? _recruitInteraction.transform : transform;
        public GameActor GetActor() => null;
        public InteractableActorSO GetData() => AtCompanion ? _talkInteractionData : null;
        public bool IsInteracting() => _stage is Stage.Recovering or Stage.Talking;
        public void StopInteract()
        {
            if (!IsInteracting()) return;
            bool wasRecovering = _stage == Stage.Recovering;
            bool closeDialogue = _dialogueRequest != null;
            _dialogueRequest?.Dispose();
            _dialogueRequest = null;
            _interactor = null;
            _stage = wasRecovering ? Stage.Lowering : Stage.AwakeCompanion;
            if (closeDialogue && Services.TryGet<IUIDialogueService>(out var ui))
                ui.CancelDialogue(_recruitDialogue.StartNode.channel);
            if (wasRecovering && !_needsRestore && isActiveAndEnabled) _clip.SetSpeed(-1);
        }
        public void OnAnimationEvent<TData>(InteractionAnimEvent animEvent, TData data) where TData : IEventData { }

        private void EnterBattle()
        {
            EnterStunned(Stage.Battle);
            TrySpawnEnemy();
        }

        private void EnterStunned(Stage stage)
        {
            _stage = stage;
            _interactionCollider.enabled = false;
            _recruitInteraction.enabled = stage == Stage.Rescued;
            _helpBubble.SetActive(false);
            _captiveMimic.enabled = false;
            Play(_stunned);
        }

        private void TrySpawnEnemy()
        {
            var player = Svc.ActorQuery?.Player;
            if (player == null || !player.IsAlive ||
                !Services.TryGet<IActorSpawnService>(out var spawn) || !spawn.IsReady) return;
            // 다른 지역에서 저장을 복원하면 조우 지점으로 돌아올 때 전투를 복구한다.
            if (_waitForReturn &&
                (player.Transform.position - transform.position).sqrMagnitude > _helpRadius * _helpRadius) return;
            _enemy = spawn.SpawnActor(_enemyActorId, transform.position, transform.rotation) as MonsterActor;
            if (_enemy == null) return;
            _waitForReturn = false;
            _enemy.OnDied += OnEnemyDied;
            _enemy.Detection?.AcquireEncounterTarget(player.Transform);
        }

        private void OnEnemyDied(MonsterActor actor)
        {
            if (actor != _enemy || _stage != Stage.Battle || _needsRestore) return;
            actor.OnDied -= OnEnemyDied;
            _stage = Stage.Rescued;
            _flags.SetFlag(_victoryFlag, true);
            _recruitInteraction.enabled = true;
        }

        private bool IsPlayerAtCompanion()
        {
            if (_interactor == null || !_interactor.IsAlive() ||
                !ReferenceEquals(_interactor, Svc.ActorQuery?.Player)) return false;
            Vector3 position = _interactor.transform.position;
            return (_recruitInteraction.ClosestPoint(position) - position).sqrMagnitude
                   <= _interactor.InteractionRadius * _interactor.InteractionRadius;
        }

        private void StartRecruitDialogue()
        {
            var dialogue = Svc.Dialogue;
            _stage = Stage.Talking;
            if (dialogue == null || dialogue.IsDialogueActive) { StopInteract(); return; }
            var request = dialogue.TryStartDialogueTracked(_recruitDialogue, OnConversationCompleted,
                _dialoguePartner, OnConversationCancelled);
            // 비어 있는 첫 노드가 같은 호출 스택에서 대화를 종료할 수도 있다.
            if (_stage != Stage.Talking) { request?.Dispose(); return; }
            _dialogueRequest = request;
            if (request == null) OnConversationCancelled();
        }

        private void OnConversationCancelled()
        {
            _dialogueRequest = null;
            StopInteract();
        }

        private void OnConversationCompleted()
        {
            _dialogueRequest = null;
            if (_stage != Stage.Talking) return;
            if (_needsRestore || !isActiveAndEnabled || !IsPlayerAtCompanion()) { StopInteract(); return; }
            _stage = Stage.Accepted;
            _interactor = null;
            _recruitInteraction.enabled = false;
            TryRecruit();
        }

        private void TryRecruit()
        {
            // 서비스 준비가 늦어져도 승리 기록부터 보존하고, 다음 틱에서 영입을 재개한다.
            _party.EnsureCharacterUnlocked(_companion);
            if (!_party.IsCharacterUnlocked(_companion)) return;
            _flags.SetFlag(_joinedFlag, true);
            Finish();
        }

        private void Finish()
        {
            _stage = Stage.Finished;
            _recruitInteraction.enabled = false;
            _interactionCollider.enabled = false;
            _helpBubble.SetActive(false);
            if (_graph.IsValid()) _graph.Destroy();
            _presentation.gameObject.SetActive(false);
        }

        private void Play(AnimationClip animation)
        {
            _presentation.gameObject.SetActive(true);
            if (!_graph.IsValid())
            {
                _graph = PlayableGraph.Create(name);
                _graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
                _output = AnimationPlayableOutput.Create(_graph, "구조", _presentation);
            }
            else if (_clip.IsValid()) _clip.Destroy();
            _clip = AnimationClipPlayable.Create(_graph, animation);
            _output.SetSourcePlayable(_clip);
            _graph.Play();
            _graph.Evaluate(0f);
        }

        private void RefreshBubble()
        {
            var player = Svc.ActorQuery?.Player;
            bool show = player != null && player.IsAlive &&
                (player.Transform.position - transform.position).sqrMagnitude <= _helpRadius * _helpRadius;
            _bubbleCamera = show && Services.TryGet<ICameraViewService>(out var cameraService)
                ? cameraService.GetMainCamera() : null;
            show &= _bubbleCamera != null;
            if (_helpBubble.activeSelf != show) _helpBubble.SetActive(show);
        }

        private void LateUpdate()
        {
            if (_stage == Stage.Captive && _bubbleCamera != null && _helpBubble.activeSelf)
                _helpBubble.transform.rotation = _bubbleCamera.transform.rotation;
        }

        private void ClearEnemy()
        {
            if (_enemy == null) return;
            _enemy.OnDied -= OnEnemyDied;
            _enemy.gameObject.SetActive(false);
            Destroy(_enemy.gameObject);
            _enemy = null;
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            StopInteract();
            if (_flags != null) _flags.OnFlagsReloaded -= RequestRestore;
            ClearEnemy();
            if (_graph.IsValid()) _graph.Destroy();
            _stage = Stage.Waiting;
            _flags = null;
            _party = null;
        }
    }
}
