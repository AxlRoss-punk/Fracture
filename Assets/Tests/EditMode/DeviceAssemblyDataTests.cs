using Fracture.Contracts;
using Fracture.Gameplay;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class DeviceAssemblyDataTests
    {
        [TestCase(false)] [TestCase(true)]
        public void DefaultsAndCampaignAssetGrantOnlyPushOnAAndKeepBothPiecesRequired(bool campaignAsset)
        {
            var data = campaignAsset
                ? AssetDatabase.LoadAssetAtPath<DeviceAssemblyData>("Assets/_SO/Gameplay/DeviceAssemblyData_Campana.asset")
                : ScriptableObject.CreateInstance<DeviceAssemblyData>();
            Assert.That(data, Is.Not.Null);
            try
            {
                var catalog = data.CreateCatalog(); var a = catalog.Find(1001); var b = catalog.Find(1002);
                Assert.That(a.Required && b.Required, Is.True);
                Assert.That(a.GrantOnPickup, Is.True); Assert.That(b.GrantOnPickup, Is.False);
                Assert.That(a.Abilities, Is.EqualTo(new[] { AbilityKind.Push }));
                Assert.That(b.Abilities, Is.EqualTo(new[] { AbilityKind.Gravity }));
                Assert.That(a.GrantMessage, Does.StartWith("Componente A instalado:").And.Contain("Empuje"));
                Assert.That(b.GrantMessage, Does.StartWith("Dispositivo ensamblado:"));
                Assert.That(catalog.Find(2001).GrantOnPickup, Is.False);
                Assert.That(catalog.Find(3001).GrantOnPickup, Is.False);
                foreach (var accepted in new[] { new ulong[0], new[] { 1001UL }, new[] { 1002UL }, new[] { 1001UL, 1002UL } })
                {
                    var state = new DeviceAssemblySnapshot(catalog, LevelId.N1, 10, true, accepted);
                    Assert.That(state.Allows(AbilityKind.Push), Is.EqualTo(state.HasPiece(1001)));
                    Assert.That(state.Allows(AbilityKind.Gravity), Is.EqualTo(accepted.Length == 2));
                    Assert.That(state.IsAssembled, Is.EqualTo(accepted.Length == 2));
                }
                foreach (var level in new[] { LevelId.N2, LevelId.N3 })
                {
                    var rules = new DeviceAssemblyRules(catalog, level, 10);
                    rules.RestartLevel(11);
                    Assert.That(rules.Snapshot.Allows(AbilityKind.Push), Is.True);
                    Assert.That(rules.Snapshot.Allows(AbilityKind.Gravity), Is.True);
                    Assert.That(rules.Snapshot.Allows(AbilityKind.Magnetism), Is.EqualTo(level == LevelId.N3));
                    Assert.That(rules.Snapshot.Allows(AbilityKind.Wind), Is.False);
                }
            }
            finally { if (!campaignAsset) Object.DestroyImmediate(data); }
        }

        [TestCase(false)] [TestCase(true)]
        public void GrantOnPickupSurvivesSerializationAndReconstructionWithoutChangingRequired(bool immediate)
        {
            var entry = new DeviceAssemblyData.PieceEntry { Id = 1, DisplayName = "Pieza", Level = LevelId.N1,
                GrantOnPickup = immediate, AbilityIds = new[] { (int)AbilityKind.Push } };
            var copy = JsonUtility.FromJson<DeviceAssemblyData.PieceEntry>(JsonUtility.ToJson(entry));
            var data = ScriptableObject.CreateInstance<DeviceAssemblyData>();
            try
            {
                using (var serialized = new SerializedObject(data))
                {
                    var pieces = serialized.FindProperty("_pieces");
                    var piece = pieces.GetArrayElementAtIndex(0);
                    piece.FindPropertyRelative("Id").longValue = copy.Id;
                    piece.FindPropertyRelative("GrantOnPickup").boolValue = copy.GrantOnPickup;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                var catalog = data.CreateCatalog();
                Assert.That(catalog.Find(1).Required, Is.True);
                Assert.That(catalog.Find(1).GrantOnPickup, Is.EqualTo(immediate));
                var state = new DeviceAssemblySnapshot(catalog, LevelId.N1, 10, true, new[] { 1UL });
                Assert.That(state.IsAssembled, Is.False);
                Assert.That(state.Allows(AbilityKind.Push), Is.EqualTo(immediate));
            }
            finally { Object.DestroyImmediate(data); }
        }

        [Test]
        public void NewPieceRowsKeepDeferredGrantsByDefault()
        {
            var piece = new DeviceAssemblyData.PieceEntry();
            Assert.That(piece.RequiredForAssembly, Is.True);
            Assert.That(piece.GrantOnPickup, Is.False);
        }
    }
}
