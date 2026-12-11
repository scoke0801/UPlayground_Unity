using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UPlayGround.Manager;
using UPlayGround.CameraSystem;
using UPlayGround.Data;
using UPlayGround.Data.Actor;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Party;
using UPlayGround.UI;

namespace UPlayGround.Dialogue
{
    /// <summary>
    /// 채널별 독립 Runner를 보유하는 대화 관리자.
    /// Main/System은 단일 실행, Monologue는 큐로 순차 처리합니다.
    /// SpeakerColorTableSO를 Addressables로 로드해 Runner/UI에 제공합니다.
    /// </summary>
    // 얼굴 복원은 Update, 애니메이션 이후 시선·깜빡임 적용은 LateUpdate 틱 등록이 필요하다.
    public partial class DialogueManager : BaseManager<DialogueManager>, IManager, IAsyncInitializableManager,
        IUpdatableManager, ILateUpdatableManager, IDialogueService, UPlayGround.UI.IUIDialogueService
    {
        // UI 레이어가 구독하는 이벤트 — 채널별로 분리
        public event Action<DialogueNodeSO> OnMainNodeEnter;
        public event Action<DialogueNodeSO> OnSystemNodeEnter;
        public event Action<DialogueNodeSO> OnMonologueNodeEnter;
        public event Action<List<ChoiceData>> OnChoicePresented;
        public event Action OnDialogueEnd;
        public event Action<DialogueChannel> OnDialogueChannelEnd;

        [Tooltip("임시 화자(대역) 배치와 등장·소멸 연출 수치. 비우면 코드 기본값을 씁니다.")]
        [SerializeField] private DialogueStageSettingsSO _stageSettings;

        [Tooltip("대사 라인마다 참여자가 취할 제스처 목록. 비우면 Resources의 기본 카탈로그를 씁니다.")]
        [SerializeField] private DialogueMotionCatalogSO _motionCatalogOverride;

        private readonly Dictionary<DialogueChannel, DialogueRunner> _runners = new();
        private readonly HashSet<DialogueChannel> _hudSuppressingChannels = new();

        // 정지·자동·스킵 상태와 대화 이력의 단일 소유자. UI는 IUIDialogueService로만 접근한다.
        private readonly DialoguePlaybackController _playback = new();

        // Main 대화의 기본 상대(비플레이어 인물). 그래프의 partner speakerId가 가리키는 대상이므로
        // 대화 도중 화자가 바뀌어도 재할당하지 않는다 — 재할당하면 지정 상대 매핑이 깨진다.
        private Transform _dialoguePartner;

        // 직전에 말한 비플레이어 인물. 플레이어가 화자인 라인의 가상선 상대를 정한다.
        private Transform _dialogueLastNonPlayerSpeaker;
        private string _dialoguePartnerOverrideSpeakerId;

        // 지정된 대화 상대. ID가 아니라 인스턴스로 들고 있어야 같은 actorId의 다른 개체가 잡히지 않는다.
        // 인터페이스가 아니라 GameActor로 들고 있어야 파괴된 액터에 Unity의 null 판정이 걸린다 —
        // 인터페이스 참조는 == null을 통과한 뒤 멤버 접근에서 MissingReferenceException을 낸다.
        private GameActor _dialoguePartnerOverrideActor;
        private int _dialogueShotSequence;

        private readonly struct DialogueLookAtPointCue
        {
            public DialogueLookAtPointCue(string pointId, Vector3 worldOffset, DialogueNodeSO ownerNode)
            {
                PointId = pointId;
                WorldOffset = worldOffset;
                OwnerNode = ownerNode;
            }

            public string PointId { get; }
            public Vector3 WorldOffset { get; }
            public DialogueNodeSO OwnerNode { get; }
        }

        private readonly struct DialogueIllustrationCue
        {
            public DialogueIllustrationCue(
                Sprite illustration,
                Sprite foregroundIllustration,
                Color color,
                DialogueIllustrationPresentation presentation,
                DialogueNodeSO ownerNode)
            {
                Illustration = illustration;
                ForegroundIllustration = foregroundIllustration;
                Color = color;
                Presentation = presentation;
                OwnerNode = ownerNode;
            }

            public Sprite Illustration { get; }
            public Sprite ForegroundIllustration { get; }
            public Color Color { get; }
            public DialogueIllustrationPresentation Presentation { get; }
            public DialogueNodeSO OwnerNode { get; }
        }

        // DialogueActionSO.Execute에는 호출 노드 인자가 없으므로 실행 범위를 잠시 보관해
        // 라인 단위 연출 큐가 다른 라인이나 채널로 새지 않게 한다.
        private DialogueChannel? _executingActionChannel;
        private DialogueNodeSO _executingActionNode;
        private bool _isExecutingSkippedNodeActions;
        private DialogueLookAtPointCue _pendingLookAtPointCue;
        private bool _hasPendingLookAtPointCue;
        private DialogueIllustrationCue _pendingIllustrationCue;
        private bool _hasPendingIllustrationCue;

        // 이번 Main 대화에서 카메라 모드를 실제로 push했는지. 종료 시 Pop 여부를 가른다.
        private bool _dialogueCameraPushed;
        private bool _ownsHudLayerVisibility;
        private bool _isClosingSessions;
        private DialogueGraphSO _presentationGraph;
        private readonly List<DialogueNodeSO> _presentationNodes = new();

        // UI가 직접 참조하는 색상 테이블 — 로드 완료 전에는 null
        public SpeakerColorTableSO ColorTable { get; private set; }
        public DialoguePaletteSO Palette { get; private set; }
        public SpeakerActorBindingTableSO SpeakerActorBindings { get; private set; }
        public SpeakerPortraitTableSO PortraitTable { get; private set; }
        public Sprite CurrentLineIllustration { get; private set; }
        public Sprite CurrentLineForegroundIllustration { get; private set; }
        public Color CurrentLineIllustrationColor { get; private set; } = Color.white;
        public DialogueIllustrationPresentation CurrentLineIllustrationPresentation { get; private set; } =
            DialogueIllustrationPresentation.None;

        #region IManager

        public void Init()
        {
            _runners[DialogueChannel.Main]      = new DialogueRunner(DialogueChannel.Main,      this, enableQueue: false);
            // System 채널은 조작을 막지 않는 하단 나레이션·이동 대화에도 사용한다.
            // 연속 트리거가 먼저 재생 중인 문장을 덮지 않도록 요청을 순서대로 보존한다.
            _runners[DialogueChannel.System]    = new DialogueRunner(DialogueChannel.System,    this, enableQueue: true);
            _runners[DialogueChannel.Monologue] = new DialogueRunner(DialogueChannel.Monologue, this, enableQueue: true);
        }

        public async UniTask InitializeAsync(CancellationToken cancellationToken)
        {
            UniTask colorTableTask = LoadColorTableAsync(cancellationToken);
            UniTask paletteTask = LoadPaletteAsync(cancellationToken);
            UniTask speakerBindingsTask = LoadSpeakerActorBindingsAsync(cancellationToken);
            UniTask portraitTableTask = LoadSpeakerPortraitTableAsync(cancellationToken);
            await UniTask.WhenAll(colorTableTask, paletteTask, speakerBindingsTask, portraitTableTask);
        }

        public void AfterInit()  { }

        public void Dispose()
        {
            foreach (var r in _runners.Values) r.Clear();

            RestoreHudAfterAllDialogues();

            _playback.SetPaused(false);
            _playback.ClearHistory();

            _dialoguePartner = null;
            _dialogueLastNonPlayerSpeaker = null;
            _dialoguePartnerOverrideSpeakerId = null;
            _dialoguePartnerOverrideActor = null;
            _dialogueShotSequence = 0;
            _dialogueCameraPushed = false;
            ClearPendingCameraLookAtPoint();
            ClearLineFocusCutaway();
            _warnedMissingFocusSpeakerIds.Clear();
            ClearDialogueIllustration();
            CameraManager.Instance?.EndDialogueSession();
            EndDialogueStage(immediate: true);

            ColorTable = null;
            Palette = null;
            SpeakerActorBindings = null;
            ClearExpressionSession();
            PortraitTable = null;
        }

        public void OnUpdate()
        {
            for (int i = 0; i < _stagedActors.Count; i++)
                if (_stagedActors[i].Actor != null && _stagedActors[i].Actor is IDialogueFaceActor faceActor) faceActor.RestoreDialogueFace();
            TickLineFocusCutaway();
            TickStageBeat();
        }
        public void OnFixedUpdate() { }
        public void OnLateUpdate()
        {
            for (int i = 0; i < _stagedActors.Count; i++)
                if (_stagedActors[i].Actor != null && _stagedActors[i].Actor is IDialogueFaceActor faceActor) faceActor.ApplyDialogueFace(IsPaused);
        }
        public void OnSceneChanged(string sceneType)
        {
            // 씬 경계를 넘은 대사는 완료로 기록하지 않는다. 종료 콜백의 재진입도 막는다.
            _isClosingSessions = true;
            try
            {
                foreach (DialogueRunner runner in _runners.Values)
                    runner.Cancel();
            }
            finally
            {
                _isClosingSessions = false;
            }
            EndDialogueStage(immediate: true);
            ClearPendingCameraLookAtPoint();
            ClearLineFocusCutaway();
            ClearDialogueIllustration();
        }

        #endregion

        // ── Public API ──────────────────────────────────────────────

        public void StartDialogue(DialogueGraphSO graph)
        {
            TryStartDialogueTracked(graph, null);
        }

        /// <summary>
        /// 어느 채널이든 대화가 재생 중이거나 큐에 남아 있는지 여부.
        /// 대화 연출을 덮는 팝업을 막으려는 소비자가 조회한다.
        /// </summary>
        public bool IsDialogueActive
        {
            get
            {
                foreach (DialogueRunner runner in _runners.Values)
                {
                    if (runner.HasPendingWork)
                        return true;
                }

                return false;
            }
        }

        /// <summary>
        /// 현재 Main 대화 라인의 자동 카메라가 씬의 CameraLookAtPoint를 바라보도록 예약한다.
        /// Talk/Choice 노드의 eventActions에서 호출하면 해당 라인에만 적용되고 다음 라인에서 자동 해제된다.
        /// </summary>
        public bool RequestCameraLookAtPoint(string pointId, Vector3 worldOffset = default)
        {
            if (string.IsNullOrWhiteSpace(pointId))
            {
                Debug.LogWarning("[Dialogue] 카메라 주시 포인트 ID가 비어 있어 요청을 무시합니다.");
                return false;
            }

            if (_executingActionChannel.HasValue
                && _executingActionChannel.Value != DialogueChannel.Main)
            {
                Debug.LogWarning("[Dialogue] 특정 포인트 주시는 Main 대화 채널에서만 사용할 수 있습니다.");
                return false;
            }

            // 스킵 중 통과한 라인의 카메라 큐가 최종 착지 노드에 적용되는 것을 막는다.
            if (_isExecutingSkippedNodeActions)
                return false;

            DialogueNodeSO ownerNode = null;
            if (_executingActionNode != null
                && (_executingActionNode.nodeType == NodeType.Talk
                    || _executingActionNode.nodeType == NodeType.Choice))
            {
                ownerNode = _executingActionNode;
            }

            _pendingLookAtPointCue = new DialogueLookAtPointCue(
                pointId.Trim(),
                worldOffset,
                ownerNode);
            _hasPendingLookAtPointCue = true;
            return true;
        }

        /// <summary>
        /// 현재 Main 대사 한 줄에 표시할 삽화를 예약한다.
        /// Talk/Choice 노드의 eventActions에서 호출하면 다음 대사 진입 시 자동 해제된다.
        /// </summary>
        public bool RequestLineIllustration(Sprite illustration, Color color)
        {
            // 연출을 지정하지 않은 호출도 정지 삽화로 남지 않게 기본 프리셋을 적용한다.
            return RequestLineIllustration(
                illustration,
                null,
                color,
                DialogueIllustrationMotionLibrary
                    .Resolve(DialogueIllustrationMotionLibrary.DefaultMotion)
                    .ToPresentation());
        }

        /// <summary>현재 Main 대사 한 줄에 이동·확대 연출이 포함된 삽화를 예약한다.</summary>
        public bool RequestLineIllustration(
            Sprite illustration,
            Color color,
            DialogueIllustrationPresentation presentation)
        {
            return RequestLineIllustration(
                illustration,
                null,
                color,
                presentation);
        }

        /// <summary>현재 Main 대사 한 줄에 배경과 전경을 합성한 삽화를 예약한다.</summary>
        public bool RequestLineIllustration(
            Sprite illustration,
            Sprite foregroundIllustration,
            Color color,
            DialogueIllustrationPresentation presentation)
        {
            if (illustration == null)
            {
                Debug.LogWarning("[Dialogue] 표시할 대화 삽화가 비어 있어 요청을 무시합니다.");
                return false;
            }

            if (_executingActionChannel.HasValue
                && _executingActionChannel.Value != DialogueChannel.Main)
            {
                Debug.LogWarning("[Dialogue] 대화 삽화는 Main 대화 채널에서만 사용할 수 있습니다.");
                return false;
            }

            // 스킵 중 지나간 줄의 삽화가 최종 착지 노드에 남지 않게 한다.
            if (_isExecutingSkippedNodeActions)
                return false;

            DialogueNodeSO ownerNode = null;
            if (_executingActionNode != null
                && (_executingActionNode.nodeType == NodeType.Talk
                    || _executingActionNode.nodeType == NodeType.Choice))
            {
                ownerNode = _executingActionNode;
            }

            _pendingIllustrationCue = new DialogueIllustrationCue(
                illustration,
                foregroundIllustration,
                color,
                presentation,
                ownerNode);
            _hasPendingIllustrationCue = true;
            return true;
        }

        public IDisposable TryStartDialogueTracked(
            DialogueGraphSO graph,
            Action onCompleted,
            IWorldActor partnerOverride = null,
            Action onCancelled = null,
            string partnerSpeakerId = null)
        {
            if (_isClosingSessions)
                return null;

            if (graph == null)
            {
                Debug.LogWarning("[Dialogue] 시작할 그래프 또는 StartNode가 없습니다.");
                return null;
            }
            if (!graph.TryValidatePlayback(out string error))
            {
                Debug.LogError($"[Dialogue] 재생할 수 없는 그래프 '{graph.name}': {error}");
                return null;
            }

            DialogueChannel channel = graph.StartNode.channel;
            if (!_runners.TryGetValue(channel, out DialogueRunner runner))
                return null;

            var request = new DialogueRequest(
                graph,
                onCompleted,
                onCancelled,
                partnerOverride,
                partnerSpeakerId);
            return runner.Enqueue(request) ? new DialogueRequestSubscription(request) : null;
        }

        public void Advance(DialogueChannel channel = DialogueChannel.Main)
        {
            // 정지의 의미를 명확히 하기 위해 정지 중에는 진행 요청 자체를 무시한다.
            if (_playback.IsPaused) return;

            _runners[channel].Advance();
        }

        public void SelectChoice(int index)
        {
            if (_playback.IsPaused) return;

            _runners[DialogueChannel.Main].SelectChoice(index);
        }

        /// <summary>현재 채널을 정상 완료로 기록하지 않고 종료한다.</summary>
        public void CancelDialogue(DialogueChannel channel = DialogueChannel.Main)
        {
            if (_runners.TryGetValue(channel, out DialogueRunner runner))
                runner.Cancel();
        }

        // ── 재생 제어 (IUIDialogueService) ───────────────────────────

        public bool IsPaused => _playback.IsPaused;
        public bool IsAuto => _playback.IsAuto;
        public float AutoAdvanceDelay => _playback.AutoAdvanceDelay;
        public float TypingSpeedScale => _playback.TypingSpeedScale;
        public IReadOnlyList<DialogueLogEntry> History => _playback.History;

        public event Action<bool> OnPauseChanged
        {
            add    => _playback.OnPauseChanged += value;
            remove => _playback.OnPauseChanged -= value;
        }

        public event Action<bool> OnAutoChanged
        {
            add    => _playback.OnAutoChanged += value;
            remove => _playback.OnAutoChanged -= value;
        }

        public event Action OnHistoryChanged
        {
            add    => _playback.OnHistoryChanged += value;
            remove => _playback.OnHistoryChanged -= value;
        }

        public event Action OnTypingCompleteRequested
        {
            add    => _playback.OnTypingCompleteRequested += value;
            remove => _playback.OnTypingCompleteRequested -= value;
        }

        public void SetPaused(bool paused) => _playback.SetPaused(paused);

        public void SetAuto(bool auto) => _playback.SetAuto(auto);

        public void CompleteTyping() => _playback.RequestTypingComplete();

        public void RequestSkip(DialogueChannel channel = DialogueChannel.Main)
        {
            if (!_runners.TryGetValue(channel, out DialogueRunner runner))
                return;

            // 스킵은 정지 상태와 모순되므로 먼저 정지를 푼다.
            _playback.SetPaused(false);
            runner.SkipToBreak();
        }

        public void ClearHistory() => _playback.ClearHistory();

        // ── Runner 이벤트 중계 ────────────────────────────────────────

        internal void NotifyDialogueBegin(
            DialogueChannel channel,
            DialogueGraphSO graph,
            IWorldActor partnerOverride,
            string partnerSpeakerId)
        {
            if (channel == DialogueChannel.Main) ClearExpressionSession();
            SuppressHudForDialogue(channel);
            if (channel == DialogueChannel.Main)
                ClearDialogueIllustration();
            BeginDialogueCameraSession(
                channel,
                graph,
                partnerOverride,
                partnerSpeakerId);
        }

        internal void NotifyNodeEnter(DialogueChannel channel, DialogueNodeSO node)
        {
            // 선택이나 노드 액션이 조건을 바꿨다면 실제로 들어온 경로에서 참여자를 다시 준비한다.
            if (channel == DialogueChannel.Main && _presentationGraph != null
                && !_presentationNodes.Contains(node))
            {
                _presentationGraph.CollectPresentationNodes(_presentationNodes, node);
                Transform player = GameObjectManager.Instance?.Player?.transform;
                SpawnMissingSpeakers(_presentationGraph, player);
                BeginDialogueStage(_presentationGraph, player);
            }
            UpdateDialogueIllustration(channel, node);
            if (channel == DialogueChannel.Main) ResolveForegroundExpression(node);
            OpenUIForChannel(channel);
            UpdateDialogueCamera(channel, node);

            switch (channel)
            {
                case DialogueChannel.Main:      OnMainNodeEnter?.Invoke(node);      break;
                case DialogueChannel.System:    OnSystemNodeEnter?.Invoke(node);    break;
                case DialogueChannel.Monologue: OnMonologueNodeEnter?.Invoke(node); break;
            }
        }

        internal void NotifyChoicePresented(List<ChoiceData> choices) =>
            OnChoicePresented?.Invoke(choices);

        internal void RunAfterMainDialogue(Action callback)
        {
            if (_executingActionChannel == DialogueChannel.Main
                && _executingActionNode?.nodeType == NodeType.End
                && !_isExecutingSkippedNodeActions
                && _runners.TryGetValue(DialogueChannel.Main, out DialogueRunner runner))
            {
                runner.OnCurrentRequestCompleted(() =>
                {
                    if (!_isClosingSessions && !runner.HasPendingWork)
                        callback();
                });
            }
        }

        internal void NotifyDialogueEnd(DialogueChannel channel)
        {
            if (channel == DialogueChannel.Main) ClearExpressionSession();
            HideUIForChannel(channel);
            if (channel == DialogueChannel.Main)
            {
                ClearDialogueIllustration();

                // 화자 Transform을 한 번도 해석하지 못한 대화는 카메라를 push한 적이 없다.
                // 그때 Pop을 부르면 대화와 무관한 모드가 스택에서 빠진다.
                if (_dialogueCameraPushed)
                    CameraManager.Instance?.PopCameraMode();

                EndDialogueCameraSession(channel);
            }

            RestoreHudAfterDialogue(channel);

            // 다른 채널이 재생 중이면 그 채널의 정지 상태를 보존한다.
            if (!IsDialogueActive)
                _playback.ResetForSessionEnd();

            OnDialogueChannelEnd?.Invoke(channel);
            OnDialogueEnd?.Invoke();
        }

        /// <summary>
        /// Talk/Choice 노드 진입을 대화 이력에 기록합니다.
        /// 화자명·초상화는 뷰(UI_Scene_Dialogue)와 같은 해석 규칙을 쓰도록 DialogueSpeakerResolver로 공용화했습니다.
        /// </summary>
        internal void RecordNodeHistory(DialogueChannel channel, DialogueNodeSO node)
        {
            if (channel == DialogueChannel.Main) ResolveExpression(node);
            if (node == null || string.IsNullOrEmpty(node.dialogueText))
                return;

            var party = PartyManager.Instance;
            PartyMemberDataSO memberData = party != null ? party.PartyMemberDataSO : null;
            CharacterActorType activeType = party != null ? party.ActiveCharacterType : CharacterActorType.None;
            CharacterActorType protagonistType = party != null
                ? party.StoryProtagonistType
                : CharacterActorType.None;
            string activeName = memberData != null ? memberData.GetName(activeType) : string.Empty;
            string protagonistName = memberData != null ? memberData.GetName(protagonistType) : string.Empty;
            string resolvedText = DialogueTextResolver.Resolve(
                node.dialogueText,
                activeName,
                protagonistName);

            _playback.RecordHistory(new DialogueLogEntry(
                DialogueSpeakerResolver.ResolveSpeakerName(node, memberData, activeType, protagonistType),
                DialogueMarkup.ToRichText(resolvedText, Palette),
                channel,
                channel == DialogueChannel.Main ? CurrentPortraitPresentation.Sprite
                    : DialogueSpeakerResolver.ResolvePortrait(node, memberData, activeType, protagonistType, PortraitTable)));
        }

        // ── Addressables 로드 ─────────────────────────────────────────

        private async UniTask LoadColorTableAsync(CancellationToken cancellationToken)
        {
            try
            {
                ColorTable = await AssetManager.Instance.LoadGlobalAsync<SpeakerColorTableSO>(
                    SpeakerColorTableSO.AddressableKey,
                    nameof(DialogueManager),
                    cancellationToken);

                Debug.Log("[DialogueManager] SpeakerColorTable 로드 완료");
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e)
            {
                Debug.LogError($"[DialogueManager] SpeakerColorTable 로드 실패: {e.Message}");
                throw;
            }
        }

        private async UniTask LoadPaletteAsync(CancellationToken cancellationToken)
        {
            try
            {
                Palette = await AssetManager.Instance.LoadGlobalAsync<DialoguePaletteSO>(
                    DialoguePaletteSO.AddressableKey,
                    nameof(DialogueManager),
                    cancellationToken);

                Debug.Log("[DialogueManager] DialoguePalette 로드 완료");
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e)
            {
                // 팔레트는 선택 기능이다. 없으면 [c:key]가 흰색으로 폴백될 뿐 대화는 정상 동작한다.
                Debug.LogWarning($"[DialogueManager] DialoguePalette 로드 실패 또는 미등록: {e.Message}");
            }
        }

        private async UniTask LoadSpeakerActorBindingsAsync(CancellationToken cancellationToken)
        {
            try
            {
                SpeakerActorBindings =
                    await AssetManager.Instance.LoadGlobalAsync<SpeakerActorBindingTableSO>(
                        SpeakerActorBindingTableSO.AddressableKey,
                        nameof(DialogueManager),
                        cancellationToken);
                Debug.Log("[DialogueManager] SpeakerActorBindingTable 로드 완료");
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[DialogueManager] SpeakerActorBindingTable 로드 실패 또는 미등록: {e.Message}");
            }
        }

        private async UniTask LoadSpeakerPortraitTableAsync(CancellationToken cancellationToken)
        {
            try
            {
                PortraitTable = await AssetManager.Instance.LoadGlobalAsync<SpeakerPortraitTableSO>(
                    SpeakerPortraitTableSO.AddressableKey,
                    nameof(DialogueManager),
                    cancellationToken);
                Debug.Log("[DialogueManager] SpeakerPortraitTable 로드 완료");
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e)
            {
                // 초상화가 없어도 대화 자체는 진행돼야 하므로 바인딩 테이블과 같이 경고로만 처리한다.
                Debug.LogWarning($"[DialogueManager] SpeakerPortraitTable 로드 실패 또는 미등록: {e.Message}");
            }
        }

        /// <summary>
        /// Main 대화 세션 시작 시 카메라 세션(가상선·인트로)을 연다.
        /// 대화 상대는 그래프에서 첫 번째 비(非)플레이어 화자로 잡는다 — 플레이어가 첫 화자여도
        /// 리버스 샷의 반대편 인물이 확정되어야 하기 때문이다.
        /// </summary>
        private void BeginDialogueCameraSession(
            DialogueChannel channel,
            DialogueGraphSO graph,
            IWorldActor partnerOverride,
            string partnerSpeakerId)
        {
            if (channel != DialogueChannel.Main || graph == null)
                return;

            _presentationGraph = graph;
            graph.CollectPresentationNodes(_presentationNodes);
            PlayerActor player = GameObjectManager.Instance?.Player;
            Transform playerTransform = player != null ? player.transform : null;

            _dialogueCameraPushed = false;
            _dialogueShotSequence = 0;
            _dialoguePartnerOverrideSpeakerId = null;
            _dialoguePartnerOverrideActor = null;
            ClearPendingCameraLookAtPoint();
            ClearLineFocusCutaway();
            _warnedMissingFocusSpeakerIds.Clear();

            if (partnerOverride is GameActor overrideActor && overrideActor != null)
            {
                _dialoguePartnerOverrideSpeakerId = string.IsNullOrWhiteSpace(partnerSpeakerId)
                    ? ResolveGraphPartnerSpeakerId(graph)
                    : partnerSpeakerId;
                _dialoguePartnerOverrideActor = overrideActor;
            }
            else if (partnerOverride != null)
            {
                Debug.LogWarning(
                    "[Dialogue] 지정한 대화 상대가 이미 파괴되었거나 GameActor가 아니어서"
                    + " 그래프 기준 상대로 되돌립니다.");
            }

            // 대화 상대·카메라 참여자 해석보다 먼저 세운다. 그래야 파티 합류로 사라진 인물도
            // 이 세션 동안은 실제 액터로 해석되어 상대와 구도가 정상 성립한다.
            _dialoguePartner = null;
            _dialogueLastNonPlayerSpeaker = null;
            EndDialogueStage(immediate: true);
            BeginStoryProtagonistPresentation();
            SpawnMissingSpeakers(graph, playerTransform);

            // 지정 상대는 인스턴스를 그대로 쓴다. ID로 다시 찾으면 같은 actorId를 가진
            // 다른 개체(씬 중복 배치)가 잡혀 카메라가 엉뚱한 곳을 비춘다.
            _dialoguePartner = _dialoguePartnerOverrideActor != null
                ? _dialoguePartnerOverrideActor.transform
                : ResolveGraphPartnerTransform(graph, playerTransform);

            _dialogueLastNonPlayerSpeaker = _dialoguePartner;

            CameraManager.Instance?.BeginDialogueSession(
                CollectDialogueParticipants(graph, playerTransform, _dialoguePartner));
            BeginDialogueStage(graph, playerTransform);
        }

        /// <summary>
        /// 카메라 세션의 참여자 목록을 만든다. 앞 두 명이 초기 가상선이 되므로
        /// 플레이어와 기본 대화 상대를 먼저 넣고, 그래프에 등장하는 나머지 화자를 이어 붙인다.
        /// 여기서 해석되지 않은 인물은 라인 진입 시 활성 pair 갱신이 자동 등록한다.
        /// </summary>
        private List<Transform> CollectDialogueParticipants(
            DialogueGraphSO graph,
            Transform playerTransform,
            Transform partner)
        {
            var participants = new List<Transform>();

            void Add(Transform candidate)
            {
                if (candidate != null && !participants.Contains(candidate))
                    participants.Add(candidate);
            }

            void AddSpeaker(string speakerId)
            {
                if (!string.IsNullOrEmpty(speakerId))
                    Add(ResolveSpeakerTransform(speakerId));
            }

            Add(playerTransform);
            Add(partner);

            for (int i = 0; i < _presentationNodes.Count; i++)
            {
                DialogueNodeSO node = _presentationNodes[i];
                if (node == null || node.channel != DialogueChannel.Main)
                    continue;

                if (node.nodeType != NodeType.Talk && node.nodeType != NodeType.Choice
                    && !(node.nodeType == NodeType.Event && node.stageBeat?.enabled == true))
                    continue;

                AddSpeaker(node.speakerId);
                AddSpeaker(node.listenerSpeakerId);
                if (node.stageBeat?.enabled == true)
                {
                    AddSpeaker(node.stageBeat.actorSpeakerId);
                    AddSpeaker(node.stageBeat.targetSpeakerId);
                }
            }

            return participants;
        }

        private void EndDialogueCameraSession(DialogueChannel channel)
        {
            if (channel != DialogueChannel.Main)
                return;

            _presentationGraph = null;
            _presentationNodes.Clear();
            _dialoguePartner = null;
            _dialogueLastNonPlayerSpeaker = null;
            _dialoguePartnerOverrideSpeakerId = null;
            _dialoguePartnerOverrideActor = null;
            _dialogueShotSequence = 0;
            _dialogueCameraPushed = false;
            ClearPendingCameraLookAtPoint();
            ClearLineFocusCutaway();
            _warnedMissingFocusSpeakerIds.Clear();
            CameraManager.Instance?.EndDialogueSession();
            EndDialogueStage();
        }

        private void UpdateDialogueCamera(DialogueChannel channel, DialogueNodeSO node)
        {
            if (channel != DialogueChannel.Main || node == null)
                return;

            // 이전 라인의 주목 컷은 여기서 끝난다. 새 라인이 자기 구도를 push하므로 복귀 전환은 필요 없다.
            ClearLineFocusCutaway();

            bool hasLookAtPoint = TryConsumeCameraLookAtPoint(
                node,
                out Transform lookAtPoint,
                out Vector3 lookAtWorldOffset);

            PlayerActor stagePlayer = GameObjectManager.Instance?.Player;
            Transform speaker = ResolveSpeakerTransform(node.speakerId);
            if (speaker == null)
            {
                // 파티에 합류해 월드에 없는 인물이나 스트리밍으로 빠진 인물이 말하는 라인.
                // 대역 없이 그냥 넘기면 직전 구도가 그대로 남아 사라진 액터의 좌표(빈 허공)를 계속 잡는다.
                speaker = stagePlayer != null ? stagePlayer.transform : null;
                WarnOffscreenSpeakerOnce(node.speakerId);
                if (speaker == null)
                    return;
            }

            Transform playerTransform = stagePlayer != null ? stagePlayer.transform : null;

            // 카메라가 필요로 하는 것은 "플레이어"가 아니라 화자의 반대편 인물이다.
            // 플레이어가 말할 때 listener에 플레이어를 그대로 넘기면 speaker == listener가 되어
            // 구도 계산이 퇴화하고(대상 뒤통수 샷) 리버스 샷이 성립하지 않는다.
            Transform listener = ResolveListenerTransform(node, speaker, playerTransform);
            if (listener == speaker)
                listener = null;

            // 주목 대상은 카메라뿐 아니라 화자·청자의 시선도 정하므로 카메라 구성보다 먼저 해석한다.
            Transform focusTarget = ResolveLineFocusTarget(node, speaker);

            // 시선 갱신은 녹화 카메라 라인에서도 필요하므로 카메라 분기보다 먼저 처리한다.
            UpdateDialogueStageFocus(speaker, listener, playerTransform, focusTarget);
            UpdateDialogueStageMotion(node, speaker, listener);

            // 노드에 사전 녹화가 지정되면 자동 추종 대신 녹화 카메라를 화자 기준으로 재생한다.
            // 완료 후 pop하지 않고(restorePreviousOnFinish=false) 마지막 프레임을 유지 → 다음 노드가 카메라 교체.
            if (node.cameraRecording != null)
            {
                if (hasLookAtPoint)
                {
                    Debug.LogWarning(
                        $"[Dialogue] 노드 '{node.name}'은 녹화 카메라를 사용하므로 특정 포인트 주시 요청을 적용하지 않습니다.",
                        node);
                }

                if (focusTarget != null)
                {
                    Debug.LogWarning(
                        $"[Dialogue] 노드 '{node.name}'은 녹화 카메라를 사용하므로 주목 컷을 적용하지 않습니다."
                        + " 주목 연출은 녹화 안에서 저작하세요.",
                        node);
                }

                bool pushed = CameraManager.Instance?.PushDialogueCameraRecording(
                    node.cameraRecording,
                    anchorOverride: BuildSpeakerAnchor(node.speakerId),
                    onComplete: null,
                    restorePreviousOnFinish: false) ?? false;

                _dialogueCameraPushed |= pushed;
                return;
            }

            // 이번 라인의 가상선을 정의하는 두 인물을 카메라 세션에 알린다.
            CameraManager.Instance?.UpdateDialogueActivePair(speaker, listener);

            if (playerTransform == null || speaker != playerTransform)
                _dialogueLastNonPlayerSpeaker = speaker;

            var request = new DialogueShotRequest
            {
                Speaker = speaker,
                Listener = listener,
                ReactionSubject = ResolveReactionSubject(node, speaker),
                LookAtTarget = hasLookAtPoint ? lookAtPoint : null,
                LookAtWorldOffset = hasLookAtPoint ? lookAtWorldOffset : Vector3.zero,
                ShotType = node.shotType,
                Transition = node.shotTransition,
                DistanceOverride = node.shotDistanceOverride,
                LookAtHeightOffset = node.shotLookAtHeightOffset,
                IsChoicePhase = node.nodeType == NodeType.Choice,
                LineLength = node.dialogueText != null ? node.dialogueText.Length : 0,
                SequenceId = NextDialogueShotSequence()
            };

            _dialogueCameraPushed |= CameraManager.Instance?.PushDialogueCamera(request) ?? false;

            // 주목 컷은 라인 구도를 push한 뒤 예약한다 — 복귀할 구도가 확정돼 있어야 한다.
            BeginLineFocusCutaway(node, focusTarget, request);
        }

        /// <summary>DialogueActionSO를 호출 노드 범위 안에서 실행해 라인 연출 큐의 소유 범위를 보존한다.</summary>
        internal void ExecuteNodeActions(
            DialogueChannel channel,
            DialogueNodeSO node,
            bool isSkipping)
        {
            DialogueChannel? previousChannel = _executingActionChannel;
            DialogueNodeSO previousNode = _executingActionNode;
            bool wasExecutingSkippedActions = _isExecutingSkippedNodeActions;

            _executingActionChannel = channel;
            _executingActionNode = node;
            _isExecutingSkippedNodeActions = isSkipping;

            try
            {
                if (node?.eventActions == null)
                    return;

                for (int i = 0; i < node.eventActions.Count; i++)
                    node.eventActions[i]?.Execute();
            }
            finally
            {
                _executingActionChannel = previousChannel;
                _executingActionNode = previousNode;
                _isExecutingSkippedNodeActions = wasExecutingSkippedActions;
            }
        }

        private bool TryConsumeCameraLookAtPoint(
            DialogueNodeSO node,
            out Transform lookAtPoint,
            out Vector3 worldOffset)
        {
            lookAtPoint = null;
            worldOffset = Vector3.zero;

            if (!_hasPendingLookAtPointCue)
                return false;

            DialogueLookAtPointCue cue = _pendingLookAtPointCue;
            ClearPendingCameraLookAtPoint();

            if (cue.OwnerNode != null && cue.OwnerNode != node)
                return false;

            if (!CameraLookAtPoint.TryResolve(cue.PointId, out lookAtPoint))
            {
                Debug.LogWarning(
                    $"[Dialogue] 활성 CameraLookAtPoint를 찾지 못했습니다: '{cue.PointId}'",
                    node);
                return false;
            }

            worldOffset = cue.WorldOffset;
            return true;
        }

        private void ClearPendingCameraLookAtPoint()
        {
            _pendingLookAtPointCue = default;
            _hasPendingLookAtPointCue = false;
        }

        private void UpdateDialogueIllustration(DialogueChannel channel, DialogueNodeSO node)
        {
            if (channel != DialogueChannel.Main)
                return;

            bool persistsFromPreviousLine = CurrentLineIllustration != null
                                            && CurrentLineIllustrationPresentation
                                                .PersistAcrossFollowingLines;
            if (!_hasPendingIllustrationCue && persistsFromPreviousLine)
                return;

            CurrentLineIllustration = null;
            CurrentLineForegroundIllustration = null;
            CurrentLineIllustrationColor = Color.white;
            CurrentLineIllustrationPresentation = DialogueIllustrationPresentation.None;
            if (!_hasPendingIllustrationCue)
                return;

            DialogueIllustrationCue cue = _pendingIllustrationCue;
            _pendingIllustrationCue = default;
            _hasPendingIllustrationCue = false;

            if (cue.OwnerNode != null && cue.OwnerNode != node)
                return;

            CurrentLineIllustration = cue.Illustration;
            CurrentLineForegroundIllustration = cue.ForegroundIllustration;
            CurrentLineIllustrationColor = cue.Color;
            CurrentLineIllustrationPresentation = cue.Presentation;
        }

        private void ClearDialogueIllustration()
        {
            CurrentLineIllustration = null;
            CurrentLineForegroundIllustration = null;
            CurrentLineIllustrationColor = Color.white;
            CurrentLineIllustrationPresentation = DialogueIllustrationPresentation.None;
            _pendingIllustrationCue = default;
            _hasPendingIllustrationCue = false;
        }

        /// <summary>
        /// 이 라인의 대화 상대(가상선의 반대쪽 끝)를 해석한다.
        /// 노드가 지정하면 그것을 쓰고, 없으면 화자 기준 자동 폴백이다.
        /// 화자 자신을 가리키면 구도 계산이 퇴화하므로 무시한다.
        /// </summary>
        private Transform ResolveListenerTransform(
            DialogueNodeSO node,
            Transform speaker,
            Transform playerTransform)
        {
            if (!string.IsNullOrEmpty(node.listenerSpeakerId))
            {
                Transform authored = ResolveSpeakerTransform(node.listenerSpeakerId);
                if (authored != null && authored != speaker)
                    return authored;
            }

            if (speaker != playerTransform)
                return playerTransform;

            // 플레이어가 말하는 라인은 직전에 말한 비플레이어 인물을 상대로 본다.
            // 3인 이상 대화에서 상대가 바뀌어도 마지막으로 말을 건 인물과의 축이 유지된다.
            return _dialogueLastNonPlayerSpeaker != null
                ? _dialogueLastNonPlayerSpeaker
                : _dialoguePartner;
        }

        /// <summary>리액션 샷 대상 해석. 화자 자신을 가리키면 무시한다.</summary>
        private Transform ResolveReactionSubject(DialogueNodeSO node, Transform speaker)
        {
            if (string.IsNullOrEmpty(node.reactionSpeakerId))
                return null;

            Transform subject = ResolveSpeakerTransform(node.reactionSpeakerId);
            return subject != null && subject != speaker ? subject : null;
        }

        /// <summary>그래프에서 첫 번째로 등장하는 비플레이어 화자의 Transform을 찾는다.</summary>
        private Transform ResolveGraphPartnerTransform(DialogueGraphSO graph, Transform playerTransform)
        {
            for (int i = 0; i < _presentationNodes.Count; i++)
            {
                DialogueNodeSO node = _presentationNodes[i];
                if (node == null
                    || node.channel != DialogueChannel.Main
                    || string.IsNullOrEmpty(node.speakerId))
                    continue;

                if (node.nodeType != NodeType.Talk && node.nodeType != NodeType.Choice
                    && !(node.nodeType == NodeType.Event && node.stageBeat?.enabled == true))
                    continue;

                if (DialogueSpeakerResolver.IsActivePlayerSpeaker(node.speakerId)
                    || DialogueSpeakerResolver.IsProtagonistSpeaker(node.speakerId))
                    continue;

                Transform candidate = ResolveSpeakerTransform(node.speakerId);
                if (candidate != null && candidate != playerTransform)
                    return candidate;
            }

            return null;
        }

        private string ResolveGraphPartnerSpeakerId(DialogueGraphSO graph)
        {
            for (int i = 0; i < _presentationNodes.Count; i++)
            {
                DialogueNodeSO node = _presentationNodes[i];
                if (node == null
                    || node.channel != DialogueChannel.Main
                    || string.IsNullOrEmpty(node.speakerId))
                    continue;

                if (node.nodeType != NodeType.Talk && node.nodeType != NodeType.Choice
                    && !(node.nodeType == NodeType.Event && node.stageBeat?.enabled == true))
                    continue;

                if (!DialogueSpeakerResolver.IsActivePlayerSpeaker(node.speakerId)
                    && !DialogueSpeakerResolver.IsProtagonistSpeaker(node.speakerId))
                    return node.speakerId;
            }

            return null;
        }

        private int NextDialogueShotSequence()
        {
            _dialogueShotSequence = _dialogueShotSequence == int.MaxValue
                ? 1
                : _dialogueShotSequence + 1;
            return _dialogueShotSequence;
        }

        // 녹화 카메라를 현재 화자 기준으로 앵커링한다 → 같은 녹화를 여러 화자에 재사용 가능.
        private CameraSnapshotActorReference BuildSpeakerAnchor(string speakerId)
        {
            string actorId = ResolveActorId(speakerId);

            // 화자가 월드에 없으면(파티 합류·스트리밍) 활성 플레이어를 대역으로 앵커링한다.
            // 존재하지 않는 ActorId를 그대로 넘기면 녹화 카메라가 원점 기준으로 재생된다.
            if (string.IsNullOrEmpty(actorId) || FindActorInstance(actorId) == null)
                return CameraSnapshotActorReference.ActivePlayer();

            return new CameraSnapshotActorReference
            {
                enabled = true,
                useActivePlayerWhenEmpty = false,
                actorIdType = ActorIdType.None,
                actorId = actorId,
                socketType = ActorSocketType.Center
            };
        }

        private Transform ResolveSpeakerTransform(string speakerId)
        {
            PlayerActor player = GameObjectManager.Instance?.Player;
            if (player != null && Services.TryGet<IPartyService>(out var speakerParty)
                && SpeakerActorBindings != null
                && SpeakerActorBindings.IsCharacterSpeaker(speakerId, speakerParty.ActiveCharacterType))
                return player.transform;
            if (DialogueSpeakerResolver.IsActivePlayerSpeaker(speakerId))
                return player != null ? player.transform : null;

            if (DialogueSpeakerResolver.IsProtagonistSpeaker(speakerId))
            {
                PartyManager party = PartyManager.Instance;
                if (party == null
                    || party.ActiveCharacterType != party.StoryProtagonistType)
                    return null;

                return player != null ? player.transform : null;
            }

            // 지정 상대는 _dialoguePartner가 아직 정해지기 전(대역 스폰 판정 시점)에도 해석돼야 한다.
            // 놓치면 이미 월드에 있는 상대를 못 찾은 것으로 보고 대역을 중복으로 세운다.
            if (_dialoguePartnerOverrideActor != null
                && string.Equals(
                    speakerId,
                    _dialoguePartnerOverrideSpeakerId,
                    StringComparison.Ordinal))
            {
                return _dialoguePartnerOverrideActor.transform;
            }

            string actorId = ResolveActorId(speakerId);
            if (string.IsNullOrEmpty(actorId))
                return null;

            GameActor actor = FindActorInstance(actorId);
            return actor != null ? actor.transform : null;
        }

        private string ResolveActorId(string speakerId)
        {
            if (string.IsNullOrEmpty(speakerId))
                return null;

            PlayerActor player = GameObjectManager.Instance?.Player;
            if (player != null && Services.TryGet<IPartyService>(out var speakerParty)
                && SpeakerActorBindings != null
                && SpeakerActorBindings.IsCharacterSpeaker(speakerId, speakerParty.ActiveCharacterType))
                return player.ActorId;
            if (DialogueSpeakerResolver.IsActivePlayerSpeaker(speakerId))
                return player != null ? player.ActorId : null;

            if (DialogueSpeakerResolver.IsProtagonistSpeaker(speakerId))
            {
                PartyManager party = PartyManager.Instance;
                return party != null
                       && party.ActiveCharacterType == party.StoryProtagonistType
                       && player != null
                    ? player.ActorId
                    : null;
            }

            if (_dialoguePartnerOverrideActor != null
                && string.Equals(
                    speakerId,
                    _dialoguePartnerOverrideSpeakerId,
                    StringComparison.Ordinal))
            {
                return _dialoguePartnerOverrideActor.ActorId;
            }

            if (SpeakerActorBindings != null &&
                SpeakerActorBindings.TryGetActorId(speakerId, out string actorId))
                return actorId;

            return speakerId;
        }

        /// <summary>
        /// 대화 연출에 쓸 수 있는(화면에 실제로 존재하는) 액터만 찾는다.
        /// 액터 등록은 Awake~Destroy 수명이라 숨겨진 액터도 목록에 남는다 —
        /// 이를 걸러내지 않으면 영입 후 비활성화된 조우 액터의 좌표를 카메라가 잡아 빈 허공을 프레이밍한다.
        /// </summary>
        private static GameActor FindActorInstance(string actorId)
        {
            var objectManager = GameObjectManager.Instance;
            if (objectManager != null)
            {
                IReadOnlyList<GameActor> actors = objectManager.AllActors;
                for (int i = 0; i < actors.Count; i++)
                {
                    GameActor actor = actors[i];
                    if (actor != null && actor.ActorId == actorId && IsStageableActor(actor))
                        return actor;
                }
            }

            var spawned = ActorSpawnManager.Instance?.GetSpawnedActors(actorId);
            if (spawned == null)
                return null;

            for (int i = 0; i < spawned.Count; i++)
            {
                if (IsStageableActor(spawned[i]))
                    return spawned[i];
            }

            return null;
        }

        /// <summary>숨겨졌거나 죽은 액터는 대화 연출 대상이 아니다.</summary>
        private static bool IsStageableActor(GameActor actor)
        {
            if (actor == null || !actor.gameObject.activeInHierarchy)
                return false;

            return actor is not MonsterActor monster || monster.IsAlive();
        }

        // ── UI 열기/닫기 ─────────────────────────────────────────────

        private void SuppressHudForDialogue(DialogueChannel channel)
        {
            if (!HidesHud(channel) || !_hudSuppressingChannels.Add(channel))
                return;

            if (_hudSuppressingChannels.Count == 1)
                _ownsHudLayerVisibility = UIManager.Instance?.HideHudLayer() == true;
        }

        private void RestoreHudAfterDialogue(DialogueChannel channel)
        {
            if (!HidesHud(channel) || !_hudSuppressingChannels.Remove(channel))
                return;

            if (_hudSuppressingChannels.Count == 0)
                RestoreHudAfterAllDialogues();
        }

        private void RestoreHudAfterAllDialogues()
        {
            _hudSuppressingChannels.Clear();
            if (_ownsHudLayerVisibility)
                UIManager.Instance?.ShowHudLayer();

            _ownsHudLayerVisibility = false;
        }

        private void OpenUIForChannel(DialogueChannel channel)
        {
            ShowIfHidden(ChannelToUIKey(channel));

            // 재생 컨트롤 바는 플레이어가 진행을 제어하는 채널에서만 띄운다(System은 알림형이라 제외).
            if (!HasControlBar(channel))
                return;

            if (channel == DialogueChannel.Main
                && CurrentLineIllustrationPresentation.IsCinematicNarration)
            {
                HideIfActive(DialogueUIKeys.DialogueBacklog);
                HideIfActive(DialogueUIKeys.DialogueControlBar);
                return;
            }

            ShowIfHidden(DialogueUIKeys.DialogueControlBar);
        }

        private void HideUIForChannel(DialogueChannel channel)
        {
            HideIfActive(ChannelToUIKey(channel));

            DialogueChannel otherChannel = channel == DialogueChannel.Main
                ? DialogueChannel.Monologue : DialogueChannel.Main;
            if (HasControlBar(channel) && !_runners[otherChannel].HasPendingWork)
            {
                HideIfActive(DialogueUIKeys.DialogueBacklog);
                HideIfActive(DialogueUIKeys.DialogueControlBar);
            }
        }

        private static bool HasControlBar(DialogueChannel channel) =>
            channel == DialogueChannel.Main || channel == DialogueChannel.Monologue;

        private static bool HidesHud(DialogueChannel channel) =>
            channel == DialogueChannel.Main || channel == DialogueChannel.Monologue;

        private static void ShowIfHidden(string key)
        {
            // 컨트롤 바·이력은 프로젝트에 아직 등록되지 않았을 수 있으므로 없으면 조용히 건너뛴다.
            if (UIManager.Instance.GetUIPrefabEntry(key) == null)
                return;

            if (!UIManager.Instance.IsUIActive(key))
                UIManager.Instance.ShowUI(key);
        }

        private static void HideIfActive(string key)
        {
            if (UIManager.Instance.IsUIActive(key))
                UIManager.Instance.HideUI(key);
        }

        private static string ChannelToUIKey(DialogueChannel channel) => channel switch
        {
            DialogueChannel.Main      => DialogueUIKeys.MainDialogue,
            DialogueChannel.System    => DialogueUIKeys.SystemDialogue,
            DialogueChannel.Monologue => DialogueUIKeys.MonologueDialogue,
            _                         => DialogueUIKeys.MainDialogue
        };
    }

    // ─────────────────────────────────────────────────────────────────
    /// <summary>
    /// 단일 채널의 그래프 실행 FSM.
    /// enableQueue=true 이면 실행 중 요청된 그래프를 큐에 쌓아 순차 처리합니다.
    /// </summary>
    internal sealed class DialogueRequest
    {
        private Action _onCompleted;
        private Action _onCancelled;

        public DialogueRequest(
            DialogueGraphSO graph,
            Action onCompleted,
            Action onCancelled,
            IWorldActor partnerOverride,
            string partnerSpeakerId)
        {
            Graph = graph;
            PartnerOverride = partnerOverride;
            PartnerSpeakerId = partnerSpeakerId;
            _onCompleted = onCompleted;
            _onCancelled = onCancelled;
        }

        public DialogueGraphSO Graph { get; }
        public IWorldActor PartnerOverride { get; }
        public string PartnerSpeakerId { get; }
        public Action AfterCompletion { private get; set; }

        public void Complete()
        {
            Action callback = _onCompleted;
            Action afterCompletion = AfterCompletion;
            _onCompleted = null;
            _onCancelled = null;
            AfterCompletion = null;
            callback?.Invoke();
            afterCompletion?.Invoke();
        }

        public void Cancel()
        {
            Action callback = _onCancelled;
            _onCompleted = null;
            _onCancelled = null;
            AfterCompletion = null;
            callback?.Invoke();
        }

        public void DetachCallbacks()
        {
            _onCompleted = null;
            _onCancelled = null;
        }
    }

    internal sealed class DialogueRequestSubscription : IDisposable
    {
        private DialogueRequest _request;

        public DialogueRequestSubscription(DialogueRequest request)
        {
            _request = request;
        }

        public void Dispose()
        {
            _request?.DetachCallbacks();
            _request = null;
        }
    }

    internal class DialogueRunner
    {
        private readonly DialogueChannel  _channel;
        private readonly DialogueManager  _manager;
        private readonly bool             _enableQueue;
        private readonly Queue<DialogueRequest> _queue = new();

        // 스킵 안전장치 — 순환 그래프에서 무한 루프를 막는 전이 횟수 상한
        private const int MaxSkipTransitions = 512;

        private readonly HashSet<string> _skipVisitedNodeIds = new();
        private bool _isSkipping;
        private int _immediateTransitionDepth;

        private DialogueRequest _currentRequest;
        private DialogueGraphSO _currentGraph;
        private DialogueNodeSO  _currentNode;
        private readonly List<ChoiceData> _visibleChoices = new();
        public  bool            IsRunning { get; private set; }

        public void OnCurrentRequestCompleted(Action callback)
        {
            if (_currentRequest != null)
                _currentRequest.AfterCompletion = callback;
        }

        /// <summary>실행 중이거나 대기 큐에 요청이 남아 있는지 여부.</summary>
        public  bool            HasPendingWork => IsRunning || _queue.Count > 0;

        public DialogueRunner(DialogueChannel channel, DialogueManager manager, bool enableQueue)
        {
            _channel     = channel;
            _manager     = manager;
            _enableQueue = enableQueue;
        }

        public bool Enqueue(DialogueRequest request)
        {
            if (!IsRunning)
            {
                Run(request);
                return true;
            }

            if (_enableQueue)
            {
                _queue.Enqueue(request);
                return true;
            }
            else
                Debug.LogWarning($"[Dialogue] {_channel} 채널 실행 중 — 새 그래프 무시됨: {request.Graph.name}");

            return false;
        }

        public void Advance()
        {
            if (!IsRunning || _currentNode == null) return;
            if (_currentNode.nodeType == NodeType.Choice) return;
            if (_channel == DialogueChannel.Main && _manager.IsStageBeatActive)
            {
                if (!_isSkipping) return;
                _manager.CancelStageBeat();
            }
            MoveToNode(_currentNode.nextNodeId);
        }

        /// <summary>
        /// 대화 스킵(강) — 선택지(Choice) 또는 종료(End)를 만날 때까지 노드를 연속 진행합니다.
        /// 통과하는 노드의 eventActions(플래그·퀘스트)는 정상 실행되므로 진행 상태 부작용이 보존됩니다.
        /// 순환 그래프에서 멈추지 않는 것을 막기 위해 전이 횟수 상한과 방문 감지를 둡니다.
        /// </summary>
        public void SkipToBreak()
        {
            if (!IsRunning || _currentNode == null) return;

            // 이미 선택지에 서 있으면 스킵할 대상이 없다.
            if (_currentNode.nodeType == NodeType.Choice) return;

            _isSkipping = true;
            try
            {
                _skipVisitedNodeIds.Clear();

                int transitions = 0;
                while (IsRunning && _currentNode != null && _currentNode.nodeType != NodeType.Choice)
                {
                    if (++transitions > MaxSkipTransitions)
                    {
                        Debug.LogWarning(
                            $"[Dialogue] {_channel} 스킵 전이 상한({MaxSkipTransitions}) 초과 — 순환 그래프 의심. 중단합니다.");
                        break;
                    }

                    if (!string.IsNullOrEmpty(_currentNode.nodeId) &&
                        !_skipVisitedNodeIds.Add(_currentNode.nodeId))
                    {
                        Debug.LogWarning(
                            $"[Dialogue] {_channel} 스킵 중 노드 순환 감지: {_currentNode.nodeId} — 중단합니다.");
                        break;
                    }

                    DialogueNodeSO before = _currentNode;
                    Advance();

                    // Advance가 아무 전이도 일으키지 못하면(라우팅 누락 등) 무한 루프가 되므로 빠져나온다.
                    if (IsRunning && ReferenceEquals(before, _currentNode))
                        break;
                }
            }
            finally
            {
                _isSkipping = false;
                _skipVisitedNodeIds.Clear();
            }

            // 스킵 중 억제했던 UI 통지를 최종 착지 노드에 대해 한 번만 발행한다.
            if (IsRunning && _currentNode != null)
                NotifyEnterForCurrentNode();
        }

        public void SelectChoice(int index)
        {
            if (_currentNode?.nodeType != NodeType.Choice) return;
            if (index < 0 || index >= _visibleChoices.Count) return;
            ChoiceData choice = _visibleChoices[index];
            if (choice.displayCondition != null && !choice.displayCondition.Evaluate()) return;
            MoveToNode(choice.nextNodeId);
        }

        /// <summary>현재 요청과 대기열을 완료 콜백 없이 취소하고 채널 세션을 닫는다.</summary>
        public void Cancel()
        {
            if (!IsRunning)
                return;
            if (_channel == DialogueChannel.Main)
                _manager.CancelStageBeat();

            var cancelledRequests = new List<DialogueRequest>(_queue.Count + 1);
            if (_currentRequest != null)
                cancelledRequests.Add(_currentRequest);
            while (_queue.Count > 0)
                cancelledRequests.Add(_queue.Dequeue());

            IsRunning = false;
            _currentRequest = null;
            _currentGraph = null;
            _currentNode = null;
            _visibleChoices.Clear();
            _skipVisitedNodeIds.Clear();
            _isSkipping = false;

            _manager.NotifyDialogueEnd(_channel);

            for (int i = 0; i < cancelledRequests.Count; i++)
                cancelledRequests[i].Cancel();
        }

        public void Clear()
        {
            if (_channel == DialogueChannel.Main)
                _manager.CancelStageBeat();
            _queue.Clear();
            _skipVisitedNodeIds.Clear();
            _isSkipping   = false;
            IsRunning     = false;
            _currentRequest = null;
            _currentGraph = null;
            _currentNode  = null;
            _visibleChoices.Clear();
        }

        // ── 내부 흐름 ───────────────────────────────────────────────

        private void Run(DialogueRequest request)
        {
            _currentRequest = request;
            _currentGraph = request.Graph;
            IsRunning     = true;

            // 카메라 세션은 첫 노드 진입 전에 열어야 가상선과 인트로가 첫 라인부터 적용된다.
            _manager.NotifyDialogueBegin(
                _channel,
                request.Graph,
                request.PartnerOverride,
                request.PartnerSpeakerId);

            EnterNode(request.Graph.StartNode);
        }

        private void MoveToNode(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId)) { End(); return; }

            var next = _currentGraph.GetNode(nodeId);
            if (next == null)
            {
                Debug.LogWarning($"[Dialogue] 노드를 찾을 수 없음: {nodeId}");
                Cancel();
                return;
            }
            EnterNode(next);
        }

        private void EnterNode(DialogueNodeSO node)
        {
            // Event/Condition은 입력 대기 없이 재귀 전이한다. 액션을 재실행하기 전에 막는다.
            if (_immediateTransitionDepth >= _currentGraph.nodes.Count)
            {
                Debug.LogError($"[Dialogue] 즉시 전이 순환 감지: {node.nodeId}");
                Cancel();
                return;
            }

            _immediateTransitionDepth++;
            try
            {
                EnterNodeCore(node);
            }
            finally
            {
                _immediateTransitionDepth--;
            }
        }

        private void EnterNodeCore(DialogueNodeSO node)
        {
            _currentNode = node;

            _manager.ExecuteNodeActions(_channel, node, _isSkipping);
            if (!IsRunning || _currentNode != node)
                return;

            switch (node.nodeType)
            {
                case NodeType.Talk:
                case NodeType.Choice:
                    // 스킵으로 지나친 대사도 되짚어 볼 수 있어야 하므로 이력은 항상 남긴다.
                    _manager.RecordNodeHistory(_channel, node);

                    // 스킵 중에는 통과 노드마다 타이핑을 시작하지 않고, 착지 노드에서 한 번만 통지한다.
                    if (!_isSkipping)
                        NotifyEnterForCurrentNode();
                    break;

                case NodeType.Condition:
                    var nextId = node.condition != null && node.condition.Evaluate()
                        ? node.trueNextNodeId
                        : node.falseNextNodeId;
                    MoveToNode(nextId);
                    break;

                case NodeType.Event:
                    if (!_isSkipping && _channel == DialogueChannel.Main && node.stageBeat?.enabled == true)
                    {
                        _manager.BeginStageBeat(node, () => MoveToNode(node.nextNodeId), Cancel);
                        break;
                    }
                    MoveToNode(node.nextNodeId);
                    break;

                case NodeType.End:
                    End();
                    break;
            }
        }

        // 현재 노드 기준으로 UI 통지를 발행한다. 스킵 착지 시 재사용한다.
        private void NotifyEnterForCurrentNode()
        {
            DialogueNodeSO node = _currentNode;
            if (node == null) return;

            _manager.NotifyNodeEnter(_channel, node);

            if (node.nodeType == NodeType.Choice)
            {
                _visibleChoices.Clear();
                _visibleChoices.AddRange(GetVisibleChoices(node));
                _manager.NotifyChoicePresented(_visibleChoices);
            }
        }

        private void End()
        {
            DialogueRequest completedRequest = _currentRequest;
            IsRunning     = false;
            _currentRequest = null;
            _currentGraph = null;
            _currentNode  = null;
            _visibleChoices.Clear();

            // 큐에 다음 그래프가 있으면 이어서 실행, 없으면 채널 종료 알림
            if (_enableQueue && _queue.Count > 0)
                Run(_queue.Dequeue());
            else
                _manager.NotifyDialogueEnd(_channel);

            // 호출자가 다음 대화를 열기 전에 이전 카메라·UI·참여자 홀드를 모두 반환한다.
            completedRequest?.Complete();
        }

        private static List<ChoiceData> GetVisibleChoices(DialogueNodeSO node)
        {
            var result = new List<ChoiceData>();
            foreach (var c in node.choices)
            {
                bool condMet = c.displayCondition == null || c.displayCondition.Evaluate();
                if (condMet || c.isGreyedOut) result.Add(c);
            }
            return result;
        }
    }
}
