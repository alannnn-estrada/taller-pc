using NUnit.Framework;

namespace Taller.Tests
{
    public class LevelTests
    {
        static Session Start(int level) => new Session(Levels.All[level - 1]);

        static void Safe(Session s)
        {
            s.Do(ActionId.SwitchOff, PartId.PsuSwitch);
            s.Do(ActionId.Unplug, PartId.PowerCable);
            s.Do(ActionId.Ground, PartId.Chassis);
            s.Do(ActionId.OpenPanel, PartId.SidePanel);
        }

        static void Finish(Session s)
        {
            s.Do(ActionId.ClosePanel, PartId.SidePanel);
            s.Do(ActionId.Plug, PartId.PowerCable);
            s.Do(ActionId.SwitchOn, PartId.PsuSwitch);
        }

        [Test]
        public void EveryLevelStartsBrokenAndPowerOnShowsTheSymptom()
        {
            var expected = new[] { BootKind.OkHot, BootKind.ButtonDead, BootKind.NoSignal, BootKind.Beeps, BootKind.Overheat, BootKind.Ok, BootKind.Ok };
            for (int i = 1; i <= 7; i++)
            {
                var s = Start(i);
                Assert.AreEqual(expected[i - 1], s.sim.Evaluate().kind, "level " + i);
                Assert.AreEqual(7, Levels.All.Length);
                Assert.AreEqual(3, Levels.All[i - 1].hints.Length, "hints of level " + i);
            }
        }

        [Test]
        public void Level1CleaningEverythingSafelyEarnsThreeStars()
        {
            var s = Start(1);
            Safe(s);
            foreach (var p in new[] { PartId.FanFront, PartId.FanRear, PartId.CpuFan, PartId.Gpu, PartId.PsuFan })
                s.Do(ActionId.Clean, p, (int)CleanTool.CompressedAir);
            Finish(s);
            var o = s.Do(ActionId.PowerOn, PartId.PowerButton);
            Assert.IsTrue(o.won);
            Assert.AreEqual(100, s.score);
            Assert.AreEqual(3, s.stars);
        }

        [Test]
        public void Level1WrongToolsAndUnsafeOrderCostPoints()
        {
            var s = Start(1);
            s.Do(ActionId.OpenPanel, PartId.SidePanel);
            Assert.AreEqual(85, s.score, "opening while plugged in");
            s.Do(ActionId.Clean, PartId.FanRear, (int)CleanTool.Vacuum);
            Assert.AreEqual(60, s.score, "hazard 15 (plugged, 2nd) is free of cap? vacuum 10");
            s.Do(ActionId.Clean, PartId.FanRear, (int)CleanTool.WetCloth);
            Assert.Less(s.score, 60);
            Assert.AreEqual(0.85f, s.sim.dustRear, 1e-4, "wrong tools clean nothing");
        }

        [Test]
        public void TheRightCleaningToolDependsOnThePart()
        {
            Assert.IsTrue(Session.JudgeTool(PartId.FanFront, CleanTool.Alcohol).ok);
            Assert.IsFalse(Session.JudgeTool(PartId.CpuFan, CleanTool.Alcohol).ok);
            Assert.IsFalse(Session.JudgeTool(PartId.Gpu, CleanTool.Alcohol).ok);
            Assert.IsFalse(Session.JudgeTool(PartId.PsuFan, CleanTool.Alcohol).ok);
            StringAssert.Contains("fuente", Session.JudgeTool(PartId.PsuFan, CleanTool.Vacuum).reason);
            foreach (PartId p in new[] { PartId.FanFront, PartId.CpuFan, PartId.Gpu, PartId.PsuFan })
            {
                Assert.IsTrue(Session.JudgeTool(p, CleanTool.CompressedAir).ok);
                Assert.IsTrue(Session.JudgeTool(p, CleanTool.AntistaticBrush).ok);
                Assert.IsFalse(Session.JudgeTool(p, CleanTool.Vacuum).ok);
                Assert.IsFalse(Session.JudgeTool(p, CleanTool.WetCloth).ok);
            }
        }

        [Test]
        public void AlcoholOnTheGpuCostsLittleAndCleansNothing()
        {
            var s = Start(1);
            Safe(s);
            int before = s.score;
            s.Do(ActionId.Clean, PartId.Gpu, (int)CleanTool.Alcohol);
            Assert.AreEqual(before - 3, s.score);
            Assert.AreEqual(0.85f, s.sim.dustGpu, 1e-4);
        }

        [Test]
        public void CleaningAsksForATool()
        {
            var s = Start(1);
            Safe(s);
            var o = s.Do(ActionId.Clean, PartId.FanFront, -1);
            Assert.IsTrue(o.needsTool);
        }

        [Test]
        public void Level2NeedsTheFrontHeaderAndRewardsCheckingTheSimpleThingsFirst()
        {
            var s = Start(2);
            s.Do(ActionId.Inspect, PartId.PowerCable);
            s.Do(ActionId.Inspect, PartId.PsuSwitch);
            Safe(s);
            Assert.AreEqual(100, s.score);
            s.Do(ActionId.Connect, PartId.FrontHeader);
            Finish(s);
            Assert.IsTrue(s.Do(ActionId.PowerOn, PartId.PowerButton).won);
            Assert.AreEqual(3, s.stars);
        }

        [Test]
        public void Level2SkippingTheSimpleChecksIsPenalised()
        {
            var s = Start(2);
            s.Do(ActionId.SwitchOff, PartId.PsuSwitch);
            s.Do(ActionId.Unplug, PartId.PowerCable);
            s.Do(ActionId.OpenPanel, PartId.SidePanel);
            Assert.AreEqual(95, s.score);
        }

        [Test]
        public void Level3MovingTheVideoCableFixesIt()
        {
            var s = Start(3);
            s.Do(ActionId.PowerOn, PartId.PowerButton);
            s.Do(ActionId.Inspect, PartId.Monitor);
            s.Do(ActionId.PowerOff, PartId.PowerButton);
            s.Do(ActionId.VideoToGpu, PartId.VideoCable);
            Assert.IsTrue(s.Do(ActionId.PowerOn, PartId.PowerButton).won);
        }

        [Test]
        public void Level4NeedsBothBeepFixes()
        {
            var s = Start(4);
            Assert.AreEqual("sss", s.Do(ActionId.PowerOn, PartId.PowerButton).boot.beeps);
            Safe(s);
            s.Do(ActionId.Reseat, PartId.Ram2);
            Finish(s);
            var o = s.Do(ActionId.PowerOn, PartId.PowerButton);
            Assert.AreEqual("lssssssss", o.boot.beeps);
            Assert.IsFalse(o.won);
            Safe(s);
            s.Do(ActionId.Reseat, PartId.Gpu);
            Finish(s);
            Assert.IsTrue(s.Do(ActionId.PowerOn, PartId.PowerButton).won);
        }

        [Test]
        public void Level5NeedsTheFanAndNewPaste()
        {
            var s = Start(5);
            Safe(s);
            s.Do(ActionId.Connect, PartId.CpuFanHeader);
            Finish(s);
            Assert.AreEqual(BootKind.OkHot, s.sim.Evaluate().kind, "fan alone is not enough");
            Safe(s);
            s.Do(ActionId.CoolerRemove, PartId.CpuCooler);
            s.Do(ActionId.PasteClean, PartId.CpuCooler);
            s.Do(ActionId.PasteSmall, PartId.CpuCooler);
            s.Do(ActionId.CoolerMount, PartId.CpuCooler);
            Finish(s);
            Assert.IsTrue(s.Do(ActionId.PowerOn, PartId.PowerButton).won);
        }

        [Test]
        public void Level5TooMuchPasteIsWorseThanTheRightAmount()
        {
            var s = Start(5);
            s.sim.cpuFanConnected = true;
            s.sim.coolerMounted = false;
            s.sim.paste = PasteState.None;
            s.sim.paste = PasteState.Large;
            float large = s.sim.SteadyTemp;
            s.sim.paste = PasteState.Small;
            Assert.Less(s.sim.SteadyTemp, large);
        }

        [Test]
        public void Level6WrongSlotGivesSingleChannelAndRightSlotWins()
        {
            var s = Start(6);
            Safe(s);
            s.Do(ActionId.RamOpenClips, PartId.Ram3);
            s.Do(ActionId.RamAlign, PartId.Ram3);
            s.Do(ActionId.RamPress, PartId.Ram3);
            Finish(s);
            var o = s.Do(ActionId.PowerOn, PartId.PowerButton);
            Assert.AreEqual(BootKind.OkSingleChannel, o.boot.kind);
            Assert.IsFalse(o.won);

            s = Start(6);
            Safe(s);
            s.Do(ActionId.RamOpenClips, PartId.Ram4);
            s.Do(ActionId.RamAlign, PartId.Ram4);
            s.Do(ActionId.RamPress, PartId.Ram4);
            Finish(s);
            o = s.Do(ActionId.PowerOn, PartId.PowerButton);
            Assert.IsTrue(o.won);
            Assert.AreEqual(16, s.sim.InstalledRamGb);
        }

        [Test]
        public void ForcingTheRamWithoutAligningIsPenalisedAndInstallsNothing()
        {
            var s = Start(6);
            Safe(s);
            s.Do(ActionId.RamOpenClips, PartId.Ram4);
            var o = s.Do(ActionId.RamPress, PartId.Ram4);
            Assert.AreEqual(Tone.Bad, o.tone);
            Assert.AreEqual(90, s.score);
            Assert.AreEqual(RamState.Empty, s.sim.ram[3].state);
        }

        [Test]
        public void HintsCostMorePointsEachTimeAndRunOut()
        {
            var s = Start(1);
            s.NextHint(out int c1);
            s.NextHint(out int c2);
            s.NextHint(out int c3);
            Assert.AreEqual(new[] { 5, 10, 15 }, new[] { c1, c2, c3 });
            Assert.AreEqual(70, s.score);
            Assert.IsNull(s.NextHint(out _));
        }

        [Test]
        public void PoweringOnWithoutCoolerIsRefused()
        {
            var s = Start(5);
            Safe(s);
            s.Do(ActionId.CoolerRemove, PartId.CpuCooler);
            var o = s.Do(ActionId.PowerOn, PartId.PowerButton);
            Assert.IsFalse(o.booted);
            Assert.IsFalse(s.sim.running);
        }

        [Test]
        public void InternalPartsNeedTheOpenPanel()
        {
            var s = Start(2);
            var o = s.Do(ActionId.Connect, PartId.FrontHeader);
            Assert.IsFalse(s.sim.frontHeaderOn);
            StringAssert.Contains("panel", o.message);
        }

        [Test]
        public void FollowingTheChecklistSolvesEveryLevelWithoutPenalties([Range(1, 7)] int level)
        {
            SolveByChecklist(Start(level));
        }

        [Test]
        public void TheStorageVariantOfLevelSixIsSolvableByChecklist()
        {
            var s = new Session(Levels.Storage);
            SolveByChecklist(s);
            Assert.IsTrue(s.sim.DiskInstalled);
        }

        [Test]
        public void ForgettingTheScrewLeavesTheDiskUndetected()
        {
            var s = new Session(Levels.Storage);
            Safe(s);
            s.Do(ActionId.DiskInsert, PartId.DiskBay);
            s.Do(ActionId.DiskConnect, PartId.DiskBay);
            Finish(s);
            var o = s.Do(ActionId.PowerOn, PartId.PowerButton);
            Assert.IsFalse(s.won);
            StringAssert.Contains("no aparece", o.message);
        }

        static void SolveByChecklist(Session s)
        {
            for (int guard = 0; guard < 40 && s.CurrentTask >= 0; guard++)
                foreach (var (action, part, arg) in s.Tasks[s.CurrentTask].auto)
                    s.Do(action, part, arg);
            Assert.AreEqual(-1, s.CurrentTask, "a task never completed");
            Assert.IsTrue(s.won);
            Assert.AreEqual(100, s.score);
        }

        [Test]
        public void ChecklistStartsUndone()
        {
            foreach (var level in Levels.All)
            {
                var s = new Session(level);
                Assert.AreEqual(0, s.TasksDone, "level " + level.number);
                Assert.Greater(s.Tasks.Length, 3);
            }
        }

        [Test]
        public void AskingForHelpCostsPoints()
        {
            var s = Start(1);
            s.ChargeHelp();
            Assert.AreEqual(100 - Session.HelpCost, s.score);
        }

        [Test]
        public void ASwitchedOffPsuBecomesTheActiveStepBeforeThePowerTest()
        {
            var s = Start(1);
            for (int guard = 0; guard < 40 && s.CurrentTask >= 0 && s.CurrentTask < s.Tasks.Length - 1; guard++)
                foreach (var (action, part, arg) in s.Tasks[s.CurrentTask].auto) s.Do(action, part, arg);
            s.Do(ActionId.SwitchOff, PartId.PsuSwitch);
            var active = s.ActiveTask;
            Assert.AreEqual(PartId.PsuSwitch, active.part);
            foreach (var (action, part, arg) in active.auto) s.Do(action, part, arg);
            foreach (var (action, part, arg) in s.ActiveTask.auto) s.Do(action, part, arg);
            Assert.IsTrue(s.won);
        }

        [Test]
        public void SafetyFaultsAreCounted()
        {
            var s = Start(1);
            Assert.AreEqual(0, s.SafetyFaults);
            s.Do(ActionId.OpenPanel, PartId.SidePanel);
            Assert.Greater(s.SafetyFaults, 0);
        }

        [Test]
        public void EveryCustomerHasALineForEveryMood()
        {
            for (int level = 1; level <= Levels.All.Length; level++)
                foreach (Mood mood in System.Enum.GetValues(typeof(Mood)))
                    Assert.IsNotEmpty(Customers.Say(level, mood, 0), level + " " + mood);
        }

        [Test]
        public void EveryPartHasANotebookPage()
        {
            foreach (PartId part in System.Enum.GetValues(typeof(PartId)))
                Assert.Contains(PartInfo.Canon(part), PartInfo.Pages, part.ToString());
            foreach (var page in PartInfo.Pages)
            {
                Assert.IsNotEmpty(PartInfo.NotebookName(page));
                Assert.IsNotEmpty(PartInfo.About(page));
                Assert.IsNotEmpty(PartInfo.Tip(page), page.ToString());
                Assert.IsNotEmpty(PartInfo.Short(page));
            }
        }

        [Test]
        public void HelpIsCounted()
        {
            var s = Start(1);
            s.ChargeHelp();
            Assert.AreEqual(1, s.helpUsed);
        }
    }
}
