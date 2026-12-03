using Fracture.Contracts;
using Fracture.UI;
using NUnit.Framework;

namespace Fracture.Tests.EditMode
{
    public sealed class InventoryPresentationTests
    {
        [Test]
        public void InventoryShowsThreeWeaponsProgressReservationsAndCommonGrenade()
        {
            string text = InventoryPresentation.Format(D058EquipmentTestData.Catalog(),
                D058EquipmentTestData.Photo(WeaponPartState.Collected, grenade: true));
            Assert.That(text, Does.Contain("cinético-gravitatorio: 3/3"));
            Assert.That(text, Does.Contain("magnético: 0/3")); Assert.That(text, Does.Contain("viento: 0/3"));
            Assert.That(text, Does.Contain("2 reservadas para granada")); Assert.That(text, Does.Contain("Granada común: 1 · Empuje"));
            Assert.That(text, Does.Not.Contain("instalada")); Assert.That(text, Does.Not.Contain("conced"));
        }
        [Test]
        public void InstalledWeaponAndPersonalModeAreClearlyDistinguished()
        {
            string text = InventoryPresentation.Format(D058EquipmentTestData.Catalog(), D058EquipmentTestData.AllInstalled());
            Assert.That(text, Does.Contain("3/3 · instalada")); Assert.That(text, Does.Contain("Granada común: 0"));
            var selection = new WeaponSelectionSnapshot(new PlayerId(2), 3, 4, WeaponKind.Base,
                AbilityKind.Magnetism, MagneticPolarity.Negative);
            Assert.That(InventoryPresentation.Selected(selection), Does.Contain("Dispositivo base · Magnetismo −"));
        }
        [Test]
        public void MissingSnapshotsHaveReadablePendingState()
        {
            Assert.That(InventoryPresentation.Format(D058EquipmentTestData.Catalog(), null), Is.EqualTo("Inventario pendiente"));
            Assert.That(InventoryPresentation.Selected(default), Is.EqualTo("Arma personal pendiente"));
        }
    }
}
