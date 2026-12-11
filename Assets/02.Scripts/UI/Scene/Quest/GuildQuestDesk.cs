using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UPlayGround.Data.Quest;

namespace UPlayGround.UI
{
    public sealed class GuildQuestDesk : MonoBehaviour
    {
        [Serializable]
        private class Paper
        {
            public Image surface;
            public TextMeshProUGUI title;
            public TextMeshProUGUI posting;
            public TextMeshProUGUI description;
            public TextMeshProUGUI objective;
            public TextMeshProUGUI reward;
        }

        [SerializeField] private Paper[] _papers;
        [SerializeField] private Color _paperColor = Color.white;
        [SerializeField] private Color _selectedPaperColor = Color.white;

        public int Capacity => _papers.Length;

        public void Show(IReadOnlyList<QuestSO> offers)
        {
            for (int i = 0; i < _papers.Length; i++)
            {
                Paper paper = _papers[i];
                QuestSO quest = i < offers.Count ? offers[i] : null;
                paper.surface.gameObject.SetActive(quest != null);
                paper.title.text = quest != null ? quest.questName : string.Empty;
                paper.posting.text = GuildQuestOfferText.Details(quest);
                paper.description.text = quest != null ? quest.questDescription : string.Empty;
                paper.objective.text = quest != null && quest.objectives.Count > 0
                    ? quest.objectives[0].description
                    : string.Empty;
                paper.reward.text = GuildQuestOfferText.Reward(quest);
            }

            Select(-1);
        }

        public void Select(int index)
        {
            for (int i = 0; i < _papers.Length; i++)
                _papers[i].surface.color = i == index ? _selectedPaperColor : _paperColor;
        }
    }
}
