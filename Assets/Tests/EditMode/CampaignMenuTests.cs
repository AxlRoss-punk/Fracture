using System.Collections.Generic;
using Fracture.Contracts;
using Fracture.Missions;
using Fracture.UI;
using NUnit.Framework;
using UnityEngine;

namespace Fracture.Tests.EditMode
{
    public sealed class CampaignMenuTests
    {
        private CampaignData _data;
        private CampaignLoaderDouble _loader;
        private GameObject _root;
        private MainMenuController _controller;
        [SetUp]
        public void SetUp()
        {
            CampaignLaunch.Clear(); SessionLaunch.Set(SessionRole.None, null);
            _data = CampaignTestObjects.Catalog(); _loader = new CampaignLoaderDouble();
            _root = new GameObject("Menú de campaña de prueba"); _root.SetActive(false);
            _controller = _root.AddComponent<MainMenuController>();
        }
        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root); Object.DestroyImmediate(_data);
            CampaignLaunch.Clear(); SessionLaunch.Set(SessionRole.None, null);
        }

        [Test]
        public void RealControllerStartsNewCampaignAtN1WithoutDeletingMaximum()
        {
            var store = new CampaignMemoryStore { Value = "1|fracture|N3" };
            var progress = new CampaignProgress(_data, store);
            _controller.ConfigureCampaign(_data, progress.HighestReached, progress.HasProgress, loader: _loader);
            Assert.That(_controller.TryStartNewCampaign(), Is.True);
            Assert.That(_loader.LastPath, Is.EqualTo(CampaignTestObjects.N1Path));
            Assert.That(CampaignLaunch.Pending.Level, Is.EqualTo(LevelId.N1));
            Assert.That(_controller.TryStartNewCampaign() || _controller.TryContinueCampaign(), Is.False);
            Assert.That(_loader.Loads, Is.EqualTo(1));
            Assert.That(store.Value, Is.EqualTo("1|fracture|N3"));
            Assert.That(store.Saves + store.Writes, Is.Zero);
            Assert.That(SessionLaunch.HasPending, Is.False);
        }

        [Test]
        public void RealControllerContinuesAtSavedLevelWithFreshMissionContext()
        {
            _controller.ConfigureCampaign(_data, LevelId.N2, true, loader: _loader);
            Assert.That(_controller.TryContinueCampaign(), Is.True);
            Assert.That(_loader.LastPath, Is.EqualTo(CampaignTestObjects.N2Path));
            CampaignLaunchContext context = CampaignLaunch.Pending;
            Assert.That(context.Level, Is.EqualTo(LevelId.N2));
            Assert.That(context.Epoch, Is.EqualTo(1UL));
            Assert.That(context.OperationId, Is.Zero);
            Assert.That(context.WritesProgress, Is.True);
            Assert.That(CampaignLaunch.TryConsume("fracture", LevelId.N2, out _), Is.True);
            Assert.That(CampaignLaunch.TryConsume("fracture", LevelId.N2, out _), Is.False);
        }

        [TestCase(true), TestCase(false)]
        public void MissingOrDisabledSavedLevelBlocksOnlyContinueAndExplainsWhy(bool disabled)
        {
            if (disabled)
                CampaignTestObjects.Set(_data, "_levels", new List<CampaignLevelConfig>
                {
                    new CampaignLevelConfig(LevelId.N1, "N1", CampaignTestObjects.N1Path),
                    new CampaignLevelConfig(LevelId.N2, "N2", CampaignTestObjects.N2Path, enabled: false)
                });
            else _loader.Missing.Add(CampaignTestObjects.N2Path);
            var menu = new CampaignMenuPresentation(_data, _loader, LevelId.N2, true);
            Assert.That(menu.ContinueLabel, Is.EqualTo("Continuar - Nivel 2"));
            Assert.That(menu.ContinueExplanation, Does.Contain("N2 aun no disponible"));
            _controller.ConfigureCampaign(_data, LevelId.N2, true, loader: _loader);
            Assert.That(_controller.TryContinueCampaign(), Is.False);
            Assert.That(_loader.Loads, Is.Zero);
            Assert.That(_controller.TryStartNewCampaign(), Is.True);
        }

        [Test]
        public void MissingProgressDisablesContinueAndNewCampaignRemainsAvailable()
        {
            var menu = new CampaignMenuPresentation(_data, _loader, LevelId.N1, false);
            Assert.That(menu.CanContinue, Is.False);
            Assert.That(menu.ContinueExplanation, Does.Contain("Todavía"));
            Assert.That(menu.CanStartNew, Is.True);
        }

        [Test]
        public void LoadFailureRestoresRealControllerAndOldFailureCannotCancelNewAttempt()
        {
            _controller.ConfigureCampaign(_data, LevelId.N2, true, loader: _loader);
            _controller.TryContinueCampaign();
            var oldCallback = _loader.Completions[0];
            oldCallback(false);
            Assert.That(CampaignLaunch.Pending.IsValid, Is.False);
            Assert.That(_controller.TryStartNewCampaign(), Is.True);
            CampaignLaunchContext current = CampaignLaunch.Pending;
            oldCallback(false);
            Assert.That(CampaignLaunch.Pending.Equals(current), Is.True);
            Assert.That(_controller.TryContinueCampaign(), Is.False);
            Assert.That(_loader.Loads, Is.EqualTo(2));
        }

        [Test]
        public void ClosedMenuIgnoresLateCallbacks()
        {
            var menu = new CampaignMenuPresentation(_data, _loader, LevelId.N1, false);
            menu.TryStartNew();
            CampaignLaunchContext context = CampaignLaunch.Pending;
            menu.Close(); _loader.Completions[0](false);
            Assert.That(CampaignLaunch.Pending.Equals(context), Is.True);
            Assert.That(menu.TryStartNew(), Is.False);
        }

        [Test]
        public void DuplicatedCallbackCannotTurnSuccessfulLoadIntoFailure()
        {
            var menu = new CampaignMenuPresentation(_data, _loader, LevelId.N2, true);
            menu.TryContinue();
            CampaignLaunchContext context = CampaignLaunch.Pending;
            _loader.Completions[0](true); _loader.Completions[0](false);
            Assert.That(menu.IsLoading, Is.True);
            Assert.That(CampaignLaunch.Pending.Equals(context), Is.True);
        }

        [Test]
        public void WrongSceneCannotConsumeCampaignContextAndClearCancelsIt()
        {
            CampaignLaunch.Set(CampaignTestObjects.Context(LevelId.N2));
            Assert.That(CampaignLaunch.TryConsume("fracture", LevelId.N1, out _), Is.False);
            Assert.That(CampaignLaunch.Pending.IsValid, Is.False);
            CampaignLaunch.Set(CampaignTestObjects.Context());
            CampaignLaunch.Clear();
            Assert.That(CampaignLaunch.TryConsume("fracture", LevelId.N1, out _), Is.False);
        }

        [TestCase(false, LevelId.N1), TestCase(true, LevelId.N2)]
        public void CooperativeHostUsesNewOrSavedLocalLevel(bool resume, LevelId target)
        {
            _controller.ConfigureCampaign(_data, LevelId.N2, true, loader: _loader);
            Assert.That(_controller.TryHostCampaign("sala", resume), Is.True);
            Assert.That(CampaignLaunch.Pending.Level, Is.EqualTo(target));
            Assert.That(SessionLaunch.TryConsume(out var role, out var room), Is.True);
            Assert.That(role, Is.EqualTo(SessionRole.Host)); Assert.That(room, Is.EqualTo("sala"));
            Assert.That(_loader.LastPath, Is.EqualTo(resume ? CampaignTestObjects.N2Path : CampaignTestObjects.N1Path));
        }
        [Test]
        public void CooperativeJoinIgnoresLocalProgressAndBootstrapsAtN1()
        {
            _controller.ConfigureCampaign(_data, LevelId.N3, true, loader: _loader);
            Assert.That(_controller.TryJoinCampaign("sala"), Is.True);
            Assert.That(SessionLaunch.PendingRole, Is.EqualTo(SessionRole.Client));
            Assert.That(_loader.LastPath, Is.EqualTo(CampaignTestObjects.N1Path));
            // Es un arranque, no una llegada ni una orden de nivel al host.
            Assert.That(CampaignLaunch.Pending.Level, Is.EqualTo(LevelId.N1));
        }
        [Test]
        public void FailedCooperativeBootstrapClearsBothLaunchContexts()
        {
            _controller.ConfigureCampaign(_data, LevelId.N2, true, loader: _loader);
            Assert.That(_controller.TryHostCampaign("sala", true), Is.True);
            _loader.Completions[0](false);
            Assert.That(SessionLaunch.HasPending || CampaignLaunch.Pending.IsValid, Is.False);
            Assert.That(_controller.TryJoinCampaign("sala"), Is.True);
        }
    }
}
