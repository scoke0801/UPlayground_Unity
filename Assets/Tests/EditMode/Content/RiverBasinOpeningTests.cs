using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UPlayGround.Data.Actor;
using UPlayGround.Data.EnumType;
using UPlayGround.Data.Party;
using UPlayGround.Data.Quest;
using UPlayGround.Dialogue;

namespace UPlayGround.Content.Tests
{
    public sealed class RiverBasinOpeningTests
    {
        private const string ScenePath =
            "Assets/WorldBuilder/Worlds/6effd90b68ea4b3d8f8caa5197fcfe34/Preview/RiverBasin4km.unity";

        [Test]
        public void 선택_가능한_주인공과_기존_저장은_성인식과_우물가에서_같은_친구를_한_명만_만난다()
        {
            var choices = AssetDatabase.LoadAssetAtPath<CharacterSelectDatabaseSO>(
                "Assets/10.Datas/Party/CharacterSelectDatabase.asset");
            var heroes = choices.entries.Where(e => !e.locked).Select(e => e.characterType)
                .Concat(new[] { CharacterActorType.Raon, CharacterActorType.Arin }).Distinct();
            var opening = AssetDatabase.LoadAssetAtPath<DialogueGraphSO>(
                "Assets/10.Datas/Dialogue/RiverBasinOpening/DLG_RiverBasinComingOfAge.asset");
            var pictures = new SerializedObject(opening.GetNode("ceremony").eventActions.Single())
                .FindProperty("_backgroundVariants");
            var quest = AssetDatabase.LoadAssetAtPath<QuestSO>(
                "Assets/10.Datas/Quest/quest_main_river_basin_prepare.asset");
            var objective = quest.objectives.Single(o => o.objectiveId == "talk_friend");

            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool ownsPreview = !scene.isLoaded;
            if (ownsPreview) scene = EditorSceneManager.OpenPreviewScene(ScenePath);
            try
            {
                var root = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
                    .Single(t => t.name == "RiverBasinOpening");
                var presence = new SerializedObject(root.GetComponent("StoryCharacterPresence"));
                var participants = presence.FindProperty("_participants");
                foreach (var hero in heroes)
                {
                    var matches = Enumerable.Range(0, participants.arraySize)
                        .Select(participants.GetArrayElementAtIndex)
                        .Where(p => Matches(p.boxedValue, hero)).ToArray();
                    Assert.That(matches, Has.Length.EqualTo(1), hero.ToString());

                    var friend = (CharacterActorType)matches[0].FindPropertyRelative("character").intValue;
                    Assert.That(friend, Is.Not.EqualTo(hero));
                    var actor = (GameObject)matches[0].FindPropertyRelative("actor").objectReferenceValue;
                    var data = (NpcActorSO)new SerializedObject(actor.GetComponent("NpcActor"))
                        .FindProperty("_data").objectReferenceValue;
                    Assert.That(data.questMarkerLocationId, Is.EqualTo(objective.markerLocationId));
                    Assert.That(data.dialogueGraph.GetNode("offer").speakerId, Is.EqualTo(data.actorName));
                    Assert.That(data.dialogueGraph.GetNode("accept").eventActions.Any(action =>
                        new SerializedObject(action).FindProperty("_eventId")?.stringValue == objective.targetStringId),
                        Is.True, hero.ToString());

                    var image = Enumerable.Range(0, pictures.arraySize).Select(pictures.GetArrayElementAtIndex)
                        .Single(p => p.FindPropertyRelative("protagonist").intValue == (int)hero)
                        .FindPropertyRelative("illustration").objectReferenceValue;
                    Assert.That(AssetDatabase.GetAssetPath(image), Is.EqualTo($"Assets/04.Images/UI/ComingOfAge_{friend}.png"));
                }
            }
            finally
            {
                if (ownsPreview) EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        // 씬 컴포넌트는 Assembly-CSharp에 있어 실제 판정 메서드를 리플렉션으로 호출한다.
        private static bool Matches(object participant, CharacterActorType hero) =>
            (bool)participant.GetType().GetMethod("MatchesProtagonist").Invoke(participant, new object[] { hero });
    }
}
