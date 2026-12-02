using System;
using System.Collections;
using UnityEngine;
using UPlayGround.Data.WorldPuzzle;
using UPlayGround.Data.Reward;
using UPlayGround.Gameplay.World.ReactiveEnvironment;
using UPlayGround.Manager;
using UPlayGround.UI.HUD.Notification;
using SiteKind = UPlayGround.Gameplay.World.WaterkeeperPuzzleSite.SiteKind;

namespace UPlayGround.Gameplay.World
{
    /// <summary>세 발견을 저장 플래그에 기록하고, 옛 수위보다 높은 표식을 고르는 시험을 연다.</summary>
    [DisallowMultipleComponent]
    public sealed class WaterkeeperPuzzle : MonoBehaviour
    {
        private const int RiverStoneCount = 3;
        private const string RiverStones = "RiverStones";
        private const string FloodRecord = "FloodRecord";
        private const string Lookout = "Lookout";
        private const string Shelter = "Shelter";
        private const string Title = "옛 물길지기의 들";

        [SerializeField] private WaterkeeperPuzzleSO _definition;
        [SerializeField] private string _saveId;
        [SerializeField] private ReactiveEnvironmentObject _coveredRecord;
        [SerializeField] private Transform _highWaterBand;

        private IGlobalFlagService _flags;
        private IInventoryService _inventory;
        private WaterkeeperPuzzleSite[] _sites;
        private string _flagPrefix;
        private bool _isInspecting;

        internal bool IsReady => isActiveAndEnabled && _flags != null && _definition != null;

        private void Awake()
        {
            _sites = GetComponentsInChildren<WaterkeeperPuzzleSite>(true);
            _flagPrefix = _saveId + ".";
            if (_definition != null && _highWaterBand != null)
            {
                Vector3 position = _highWaterBand.position;
                position.y = _definition.highWaterElevation;
                _highWaterBand.position = position;
            }
        }

        private IEnumerator Start()
        {
            if (string.IsNullOrWhiteSpace(_saveId))
                yield break;

            while (!Services.TryGet<IGlobalFlagService>(out _flags))
                yield return null;

            _flags.OnFlagsReloaded += RefreshVisuals;
            _flags.OnFlagChanged += OnFlagChanged;
            RefreshVisuals();
        }

        private void OnDestroy()
        {
            if (_flags == null)
                return;

            _flags.OnFlagsReloaded -= RefreshVisuals;
            _flags.OnFlagChanged -= OnFlagChanged;
        }

        internal void Inspect(WaterkeeperPuzzleSite site)
        {
            if (!IsReady || _isInspecting)
                return;

            _isInspecting = true;
            try
            {
                string response = site.Kind switch
                {
                    SiteKind.RiverStone => InspectRiverStone(site),
                    SiteKind.FloodRecord => InspectFloodRecord(),
                    SiteKind.Lookout => InspectLookout(site),
                    SiteKind.Pillar => InspectPillar(),
                    SiteKind.Shelter => InspectShelter(site),
                    _ => site.Inscription
                };
                UI_Scene_Notification.ShowSystemMessage(Title, response);
            }
            finally
            {
                _isInspecting = false;
            }
        }

        private string InspectRiverStone(WaterkeeperPuzzleSite site)
        {
            if (HasFlag(RiverStones))
                return Discover(RiverStones, _definition.riverStonesReward, "첫 돌에서 마지막 돌까지 새김이 이어져 있다.");

            int next = 0;
            while (next < RiverStoneCount && HasFlag(StoneFlag(next)))
                next++;

            if (site.StoneIndex != next)
            {
                for (int i = 0; i < next; i++)
                    _flags.SetFlag(_flagPrefix + StoneFlag(i), false);

                if (site.StoneIndex != 0)
                    return site.Inscription + " 이어지던 빛이 꺼졌다. 물이 흘러오는 쪽부터 다시 살펴보자.";
            }

            _flags.SetFlag(_flagPrefix + StoneFlag(site.StoneIndex), true);
            if (site.StoneIndex == RiverStoneCount - 1)
                return Discover(RiverStones, _definition.riverStonesReward, "세 새김에 불이 들어왔다. 물길 끝에서 큰 기둥을 향한 표시가 드러났다.");

            return site.Inscription + " 새김에 희미한 빛이 들어왔다.";
        }

        private string InspectFloodRecord()
        {
            if (!HasFlag(FloodRecord) && (_coveredRecord == null || !_coveredRecord.State.isBroken))
                return "돌 틈에서 이끼 자국이 끊긴다. 느슨한 돌을 치우면 안쪽을 볼 수 있겠다.";

            return Discover(FloodRecord, _definition.floodRecordReward, "옛 기록에 큰비가 닿았던 높이가 새겨져 있다. 큰 기둥에도 같은 띠가 있다.");
        }

        private string InspectLookout(WaterkeeperPuzzleSite site)
        {
            if (!site.HasMatchingCarving)
                return site.Inscription;

            return Discover(Lookout, _definition.lookoutReward, "발밑의 새김이 큰 기둥의 무늬와 같다. 옛 물길지기가 여기서 기둥을 살폈다.");
        }

        private string InspectPillar()
        {
            if (HasFlag(Shelter))
                return Discover(Shelter, _definition.shelterReward, "큰비가 오면 물이 닿은 선 위로. 물길지기가 남긴 피난길이다.");

            if (HasAllClues())
                return "기둥을 두른 청록색 띠까지 물이 찼다. 가까운 세 표식 중 큰비에도 잠기지 않을 자리를 살펴보자.";

            return "기둥에 세 새김이 있다. 강가의 물돌, 이끼가 끊긴 돌무더기, 그리고 이 기둥과 같은 무늬가 새겨진 자리를 찾아보자.";
        }

        private string InspectShelter(WaterkeeperPuzzleSite site)
        {
            if (HasFlag(Shelter))
                return InspectPillar();
            if (!HasAllClues())
                return "물길지기의 표식이다. 큰 기둥 주변에 어떤 뜻인지 알려 줄 흔적이 있을 것 같다.";
            if (!IsAboveHighWater(site))
                return "이 표식은 기둥의 청록색 띠보다 낮다. 큰비가 오면 여기도 물에 잠기겠다.";

            return Discover(Shelter, _definition.shelterReward, "이곳은 큰비가 닿은 높이보다 높다. 물길지기가 지켜 온 피난 자리다.");
        }

        private string Discover(string clue, WaterkeeperPuzzleSO.Reward reward, string response)
        {
            if (!HasFlag(clue))
                _flags.SetFlag(_flagPrefix + clue, true);

            string experienceFlag = clue + ".Experience";
            if (reward.experience > 0 && !HasFlag(experienceFlag)
                && Svc.Reward?.TryGrant(new RewardData { exp = reward.experience }, RewardGrantTarget.BattleParty)
                    == RewardGrantResult.Success)
            {
                _flags.SetFlag(_flagPrefix + experienceFlag, true);
            }

            string rewardFlag = clue + ".Reward";
            if (HasFlag(rewardFlag) || reward.item == null || reward.count <= 0)
                return response;

            _inventory ??= Svc.Inventory;
            if (_inventory == null || !_inventory.TryAddItem(reward.item.itemId, reward.count))
                return response + " 남겨진 물건은 나중에 다시 챙길 수 있다.";

            _flags.SetFlag(_flagPrefix + rewardFlag, true);
            return response + $" {reward.item.itemName} ×{reward.count} 획득.";
        }

        private bool HasFlag(string key) => _flags.GetFlag(_flagPrefix + key);
        private bool HasAllClues() => HasFlag(RiverStones) && HasFlag(FloodRecord) && HasFlag(Lookout);
        private bool IsAboveHighWater(WaterkeeperPuzzleSite site)
            => site.ShelterMarker != null && site.ShelterMarker.position.y > _definition.highWaterElevation;
        private static string StoneFlag(int index) => $"Stone{index}";

        private void OnFlagChanged(string key, bool value)
        {
            if (key.StartsWith(_flagPrefix, StringComparison.Ordinal))
                RefreshVisuals();
        }

        private void RefreshVisuals()
        {
            foreach (WaterkeeperPuzzleSite site in _sites)
            {
                bool isSolved = site.Kind switch
                {
                    SiteKind.RiverStone => HasFlag(StoneFlag(site.StoneIndex)),
                    SiteKind.FloodRecord => HasFlag(FloodRecord),
                    SiteKind.Lookout => site.HasMatchingCarving && HasFlag(Lookout),
                    SiteKind.Pillar => HasFlag(Shelter),
                    SiteKind.Shelter => HasFlag(Shelter) && IsAboveHighWater(site),
                    _ => false
                };
                site.SetSolvedVisual(isSolved);
            }
        }
    }
}
