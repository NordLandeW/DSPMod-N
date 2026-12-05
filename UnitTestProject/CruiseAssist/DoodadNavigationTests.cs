using System.Reflection;
using System.Runtime.Serialization;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using TestAssert = Microsoft.VisualStudio.TestTools.UnitTesting.Assert;
using tanu.CruiseAssist;

namespace UnitTestProject.CruiseAssist
{
    [TestClass]
    [DoNotParallelize]
    public class DoodadNavigationTests
    {
        private GameData previousData;
        private GameScenarioLogic previousScenario;
        private UIRoot previousRoot;
        private PlayerMove_Walk walk;
        private DoodadData target;

        private static T Uninitialized<T>()
        {
            return (T)FormatterServices.GetUninitializedObject(typeof(T));
        }

        [TestInitialize]
        public void Initialize()
        {
            previousData = GameMain.data;
            previousScenario = GameMain.gameScenario;
            previousRoot = UIRoot.instance;

            var player = Uninitialized<Player>();
            typeof(Player).GetProperty("controller").SetValue(player, Uninitialized<PlayerController>());
            player.controller.movementStateInFrame = EMovementState.Sail;
            typeof(Player).GetProperty("navigation").SetValue(player, Uninitialized<PlayerNavigation>());
            var sector = Uninitialized<SpaceSector>();
            sector.enemyPool = new EnemyData[1];
            typeof(PlayerNavigation).GetProperty("sector", BindingFlags.Instance | BindingFlags.NonPublic)
                .SetValue(player.navigation, sector);

            var data = Uninitialized<GameData>();
            typeof(GameData).GetProperty("mainPlayer").SetValue(data, player);
            GameMain.data = data;
            var scenario = Uninitialized<GameScenarioLogic>();
            scenario.doodadManager = Uninitialized<DoodadManager>();
            // The object pool ID intentionally differs from both prototype IDs.
            target = new DoodadData { objId = 1, protoId = 5, cosmicMsgProtoId = 23, uPosition = new VectorLF3(10000, 0, 0) };
            scenario.doodadManager.doodadObjPool = new[] { null, target };
            GameMain.gameScenario = scenario;

            var root = Uninitialized<UIRoot>();
            root.uiGame = Uninitialized<UIGame>();
            root.uiGame.starmap = Uninitialized<UIStarmap>();
            typeof(UIRoot).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, root);
            walk = Uninitialized<PlayerMove_Walk>();
            walk.player = player;
            walk.controller = player.controller;

            CruiseAssistPlugin.ClearSelectedTarget();
            CruiseAssistPlugin.Interrupt = false;
            CruiseAssistPlugin.Enable = true;
            CruiseAssistPlugin.ReticuleTargetPlanet = null;
            CruiseAssistPlugin.ReticuleTargetStar = null;
            player.navigation.indicatorDoodadObjId = target.objId;
        }

        [TestCleanup]
        public void Cleanup()
        {
            CruiseAssistPlugin.ClearSelectedTarget();
            CruiseAssistPlugin.TargetMsg = null;
            CruiseAssistPlugin.TargetStar = null;
            CruiseAssistPlugin.TargetSelected = false;
            CruiseAssistPlugin.State = CruiseAssistState.INACTIVE;
            GameMain.data = previousData;
            GameMain.gameScenario = previousScenario;
            typeof(UIRoot).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, previousRoot);
        }

        private void Tick()
        {
            typeof(CruiseAssistPlugin).Assembly.GetType("Patch_PlayerMoveWalk")
                .GetMethod("GameTick_Prefix").Invoke(null, new object[] { walk });
        }

        [TestMethod]
        public void DeepSpaceObjectUsesObjectPoolAndActualPosition()
        {
            Tick();
            TestAssert.AreSame(target, CruiseAssistPlugin.TargetMsg);
            TestAssert.IsNull(CruiseAssistPlugin.TargetStar);
            TestAssert.AreEqual(CruiseAssistState.TO_MSG, CruiseAssistPlugin.State);
            TestAssert.IsTrue(CruiseAssistPlugin.TargetSelected);
            TestAssert.AreEqual(10000.0, CruiseAssistPlugin.TargetUPos.x);
            TestAssert.AreEqual(8000.0, CruiseAssistPlugin.TargetRange);
        }

        [TestMethod]
        public void ObjectNearAnotherStarRemainsTheNavigationTarget()
        {
            target.nearStar = new StarData { id = 2, uPosition = new VectorLF3(50000, 0, 0) };
            Tick();
            TestAssert.AreSame(target, CruiseAssistPlugin.TargetMsg);
            TestAssert.AreSame(target.nearStar, CruiseAssistPlugin.TargetStar);
            TestAssert.AreEqual(10000.0, CruiseAssistPlugin.TargetUPos.x);
        }

        [TestMethod]
        public void ArrivalClearsTheNewNavigationIndicator()
        {
            target.uPosition = new VectorLF3(1000, 0, 0);
            Tick();
            TestAssert.AreEqual(0, GameMain.mainPlayer.navigation.indicatorDoodadObjId);
            TestAssert.IsNull(CruiseAssistPlugin.SelectTargetMsg);
            TestAssert.IsFalse(CruiseAssistPlugin.TargetSelected);
        }

        [TestMethod]
        public void SwitchingFromObjectToStarKeepsTheNewTarget()
        {
            Tick();
            var star = new StarData { id = 1, uPosition = new VectorLF3(50000, 0, 0) };
            GameMain.data.galaxy = new GalaxyData { stars = new[] { star }, starCount = 1 };
            GameMain.mainPlayer.navigation.indicatorAstroId = 100;
            Tick();
            TestAssert.IsNull(CruiseAssistPlugin.TargetMsg);
            TestAssert.AreSame(star, CruiseAssistPlugin.TargetStar);
            TestAssert.AreEqual(CruiseAssistState.TO_STAR, CruiseAssistPlugin.State);
        }

        [DataTestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void CancellingObjectNavigationStopsTrackingIt(bool hasNearbyStar)
        {
            if (hasNearbyStar)
            {
                target.nearStar = new StarData { id = 2, uPosition = new VectorLF3(50000, 0, 0) };
            }
            Tick();
            GameMain.mainPlayer.navigation.indicatorDoodadObjId = 0;
            Tick();
            TestAssert.IsNull(CruiseAssistPlugin.TargetMsg);
            TestAssert.IsFalse(CruiseAssistPlugin.TargetSelected);
            TestAssert.AreEqual(CruiseAssistState.INACTIVE, CruiseAssistPlugin.State);
        }
    }
}
