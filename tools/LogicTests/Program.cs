// Regression checks for the day loop, driven only through public entry points of the game code
// (GameManager.Instance, GameLoopManager.StartDay/BeginWork/EndDay + the "Advance" input,
// MobileInput.QueueInteract + a frame tick for DeliveryService). Unity itself is replaced by the
// local adapter in UnityStubs.cs. All data is synthetic (parcels P1/P2, addresses A/B).
//
// Run:  dotnet run --project tools/LogicTests      -> exit code 0 when every check passes.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Listonosz.Core;
using Listonosz.Data;
using Listonosz.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

internal static class Program
{
    private static int _failures;
    private static int _checks;

    private static int Main()
    {
        Run("A1 GameManager: two starts in one session (no teardown) keep a single instance", A1_TwoBootstrapsSameSession);
        Run("A2 GameManager: start, teardown, start again -> fresh, identical initial state", A2_TwoPlaySessions);
        Run("A3 GameManager: scene-placed duplicate is destroyed", A3_ScenePlacedDuplicate);
        Run("B1 Fixture: two starts of the same playground fixture -> same initial day state (best score persists)", B1_FixtureTwoStarts);
        Run("B2 Fixture: a tap pending when run 1 stops does not act in run 2 (auto-start, spawn at pickup)", B2_PendingTapDoesNotLeak);
        Run("C1 DayEnd(goal reached) -> Advance -> new round", C1_DayEndByGoalToNewRound);
        Run("C2 DayEnd(timeout, parcel carried) -> Advance -> new round", C2_DayEndByTimeoutToNewRound);
        Run("C3 Previously supported: autoStartWork skips the briefing on every new round", C3_AutoStartWork);
        Run("D1 Similar labels: parcel for 'ul. Kwiatowa 1' is not accepted at 'ul. Kwiatowa 12'", D1_SimilarLabels);
        Run("D2 Identical label and id on two address assets: binding is by asset, not by text", D2_IdenticalLabels);
        Run("D3 Carrying parcels for both similar addresses: each target takes only its own", D3_BothCarried);
        Run("E1 Database: every entry bound to an existing address (typical)", E1_DatabaseTypical);
        Run("E2 Database: empty slot in the list does not count as a parcel", E2_DatabaseNullSlot);
        Run("E3 Database: the same parcel listed twice counts once", E3_DatabaseDuplicate);
        Run("E4 Database: parcel without an address is listed but can never be delivered", E4_UnboundParcel);
        Run("R1 Return to pickup with everything still carried: nothing new, bag unchanged", R1_ReturnNothingDelivered);
        Run("R2 Return to pickup after one delivery: delivered parcel is not issued again", R2_ReturnAfterDelivery);
        Run("R3 Bag limit 1: return after delivering issues the next parcel", R3_LimitedBagRefill);
        Run("R4 Bag limit 1: return while full issues nothing", R4_LimitedBagFull);
        Run("F1 Feedback: correct point -> one confetti + one sound over the address cell", F1_CorrectPoint);
        Run("F2 Feedback: wrong point -> no effects, no events, only an info log", F2_WrongPoint);
        Run("F3 Feedback: last delivery (ends the day) still celebrated; nothing after DayEnd", F3_LastDeliveryAndAfter);
        Run("S1 Channels: scene loaded, unloaded, loaded again -> same listener count, one reaction per event", S1_SceneReentry);
        Run("S2 Channels: object disabled and re-enabled inside the scene -> no extra listener", S2_DisableEnable);
        Run("S3 Channels: three re-entries in a row -> count stays flat", S3_ManyReentries);
        Run("L1 Log trail of one shift (read from logcat by the Android emulator smoke test)", L1_ShiftLogTrail);
        Run("G1 Day screens: a tap is ignored for 0.75 s after briefing/summary appear; Enter works at once", G1_TapAdvanceGuard);
        Run("G2 Day screens: movement locked on briefing and summary, free while working", G2_MovementLock);
        Run("G3 Summary report: goal reached -> score breakdown, stars, new record; weaker day keeps the record", G3_ReportGoalReached);
        Run("G4 Summary report: time ran out with a parcel in the bag", G4_ReportTimeout);
        Run("G5 Briefing text: day, goal, time, record, stops (urgent marked, list capped)", G5_BriefingText);
        Run("G6 Summary text: outcome, breakdown, record line; Polish plural and clock helpers", G6_SummaryText);
        Run("N1 Notice: pick-up, wrong address and delivery are told to the player (not only the Console)", N1_Notices);
        Run("T1 Touch: left half = floating joystick, scaled by radius, capped at 1, released on lift", T1_TouchJoystick);
        Run("T2 Touch: right-half tap queues exactly one interaction", T2_TouchTap);
        Run("T3 Touch: second left finger does not steal the joystick; vanished finger releases it", T3_TouchSecondFinger);
        Run("T4 Touch: the tap that closes the briefing does not also pick up parcels; next tap does", T4_BriefingTapDoesNotInteract);
        Run("T5 Touch: joystick held when the day ends stops moving and stays ignored until lifted", T5_HeldJoystickAtDayEnd);
        Run("M1 Build manifest (synthetic): single enabled scene = MobileBuild scene -> ok", M1_SyntheticConsistent);
        Run("M2 Build manifest (synthetic): another scene first / disabled / stale guid -> reported", M2_SyntheticMismatch);
        Run("M3 Build manifest (this repo): entry scene = MobileBuild.ScenePath, file and guid match", M3_RepoManifest);

        Console.WriteLine();
        Console.WriteLine(_failures == 0
            ? $"PASSED: {_checks} checks"
            : $"FAILED: {_failures} of {_checks} checks");
        return _failures == 0 ? 0 : 1;
    }

    // ------------------------------------------------------------------ A: GameManager

    private static void A1_TwoBootstrapsSameSession()
    {
        EnterPlayMode();
        GameManager first = GameManager.Instance;
        EnterPlayMode(); // second start of the same fixture while the first one is still alive

        Eq("live GameManager objects", 1, FakeEngine.LiveCount<GameManager>());
        Eq("Instance is the first one", true, ReferenceEquals(first, GameManager.Instance));
        Eq("init log lines", 1, CountLogs("GameManager zainicjalizowany"));
        ExitPlayMode();
    }

    private static void A2_TwoPlaySessions()
    {
        EnterPlayMode();
        GameManager first = GameManager.Instance;
        int logsRun1 = CountLogs("GameManager zainicjalizowany");
        int liveRun1 = FakeEngine.LiveCount<GameManager>();
        ExitPlayMode();

        Eq("Instance after teardown is null", true, GameManager.Instance == null);

        EnterPlayMode();
        Eq("run 2: live GameManager objects", liveRun1, FakeEngine.LiveCount<GameManager>());
        Eq("run 2: init log lines", logsRun1, CountLogs("GameManager zainicjalizowany"));
        Eq("run 2: Instance is not the destroyed one", false, ReferenceEquals(first, GameManager.Instance));
        Eq("run 2: Instance is alive", true, GameManager.Instance != null);
        ExitPlayMode();
    }

    private static void A3_ScenePlacedDuplicate()
    {
        EnterPlayMode();
        GameManager boot = GameManager.Instance;
        var dup = new GameObject("GameManager (scene)").AddComponent<GameManager>();

        Eq("duplicate destroyed", true, dup == null);
        Eq("Instance unchanged", true, ReferenceEquals(boot, GameManager.Instance));
        Eq("live GameManager objects", 1, FakeEngine.LiveCount<GameManager>());
        ExitPlayMode();
    }

    // ------------------------------------------------------------------ B: fixture started twice

    private static void B1_FixtureTwoStarts()
    {
        PlayerPrefs.DeleteAll();

        // Run 1: play one full day, leave a tap queued and parcels in the bag at exit.
        EnterPlayMode();
        Fixture f1 = Fixture.Build();
        FakeEngine.Tick(0f);
        Snapshot s1 = Snapshot.Of(f1);
        PlayFullDay(f1);
        Eq("run 1 best score after the day", 305, f1.Loop.BestScore);
        Press(); // DayEnd -> DayStart
        Press(); // DayStart -> Working
        Interact(f1, f1.PickupPos);
        MobileInput.QueueInteract(); // pending tap left behind when play stops
        ExitPlayMode();

        Eq("registry empty after teardown", 0, InteractableRegistry.All.Count);

        // Run 2: same fixture again.
        EnterPlayMode();
        Fixture f2 = Fixture.Build();
        FakeEngine.Tick(0f);
        Snapshot s2 = Snapshot.Of(f2);

        Eq("initial State", s1.State, s2.State);
        Eq("initial State is DayStart", GameState.DayStart, s2.State);
        Eq("initial Completed", s1.Completed, s2.Completed);
        Eq("initial Score", s1.Score, s2.Score);
        Eq("initial Combo", s1.Combo, s2.Combo);
        Eq("initial TimeRemaining", s1.Time, s2.Time);
        Eq("initial bag", s1.Bag, s2.Bag);
        Eq("state events at start", "DayStart", string.Join(",", f2.States));
        Eq("BestScore run 1 (empty prefs)", 0, s1.Best);
        Eq("BestScore run 2 (persisted by design)", 305, s2.Best);
        Eq("registry holds only run-2 interactables", 3, InteractableRegistry.All.Count);
        ExitPlayMode();
    }

    private static void B2_PendingTapDoesNotLeak()
    {
        PlayerPrefs.DeleteAll();
        EnterPlayMode();
        Fixture f1 = Fixture.Build(autoStartWork: true);
        FakeEngine.Tick(0f);
        MobileInput.QueueInteract(); // tap registered in the last frame before play stops
        ExitPlayMode();

        EnterPlayMode();
        Fixture f2 = Fixture.Build(autoStartWork: true);
        f2.Player.transform.position = f2.PickupPos; // spawn inside the pickup radius
        FakeEngine.Tick(0f); // first frame: Start (-> Working) then Update
        FakeEngine.Tick(0f);
        Eq("run 2 bag after first frames (no input given)", 0, f2.Inventory.Count);
        Eq("run 2 pickup events", 0, f2.Picked.Count);
        ExitPlayMode();
    }

    // ------------------------------------------------------------------ C: DayEnd -> new round

    private static void C1_DayEndByGoalToNewRound()
    {
        PlayerPrefs.DeleteAll();
        EnterPlayMode();
        Fixture f = Fixture.Build();
        FakeEngine.Tick(0f);

        PlayFullDay(f);
        Eq("day 1 ended", GameState.DayEnd, f.Loop.State);
        Eq("day 1 score (100+15) + (150+15+25)", 305, f.Loop.Score);
        Eq("day 1 stars (goal met, full time left)", 3, f.Loop.StarRating);

        Press(); // single Advance in DayEnd
        Eq("one press -> DayStart (briefing not skipped)", GameState.DayStart, f.Loop.State);
        Eq("Completed reset", 0, f.Loop.CompletedCount);
        Eq("Score reset", 0, f.Loop.Score);
        Eq("Combo reset", 0, f.Loop.Combo);
        Eq("TimeRemaining reset", 60f, f.Loop.TimeRemaining);
        Eq("StarRating reset", 0, f.Loop.StarRating);
        Eq("BestScore kept", 305, f.Loop.BestScore);
        Eq("service CompletedCount reset", 0, f.Service.CompletedCount);
        Eq("bag empty", 0, f.Inventory.Count);
        Eq("state events", "DayStart,Working,DayEnd,DayStart", string.Join(",", f.States));

        int pickedBefore = f.Picked.Count;
        Interact(f, f.PickupPos);
        Eq("no pickup during briefing", pickedBefore, f.Picked.Count);

        Press(); // DayStart -> Working
        Interact(f, f.PickupPos);
        Eq("same parcels available again", "P1,P2", Labels(f.Inventory.Carried));
        Interact(f, f.TargetAPos);
        Eq("day 2 first delivery scores like day 1 (combo restarted)", 115, f.Loop.Score);
        ExitPlayMode();
    }

    private static void C2_DayEndByTimeoutToNewRound()
    {
        PlayerPrefs.DeleteAll();
        EnterPlayMode();
        Fixture f = Fixture.Build();
        FakeEngine.Tick(0f);

        Press(); // Working
        Interact(f, f.PickupPos);
        Interact(f, f.TargetAPos); // P1 delivered, P2 still in the bag
        FakeEngine.Tick(61f);      // time runs out

        Eq("day 1 ended by timeout", GameState.DayEnd, f.Loop.State);
        Eq("TimeRemaining clamped to 0", 0f, f.Loop.TimeRemaining);
        Eq("carried P2 failed exactly once", "P2", Labels(f.Failed));
        Eq("day 1 score", 115, f.Loop.Score);
        Eq("day 1 stars (50%)", 1, f.Loop.StarRating);

        Press(); // DayEnd -> DayStart
        Eq("DayStart", GameState.DayStart, f.Loop.State);
        Eq("TimeRemaining back to full", 60f, f.Loop.TimeRemaining);
        Eq("Score reset", 0, f.Loop.Score);
        Eq("no extra failures on reset", 1, f.Failed.Count);

        Press(); // Working
        FakeEngine.Tick(1f);
        Eq("still Working after 1 s (timer restarted, no instant DayEnd)", GameState.Working, f.Loop.State);
        Eq("TimeRemaining 59", 59f, f.Loop.TimeRemaining);
        Interact(f, f.PickupPos);
        Eq("both parcels (delivered and failed) available again", "P1,P2", Labels(f.Inventory.Carried));
        ExitPlayMode();
    }

    private static void C3_AutoStartWork()
    {
        PlayerPrefs.DeleteAll();
        EnterPlayMode();
        Fixture f = Fixture.Build(autoStartWork: true);
        FakeEngine.Tick(0f);
        Eq("auto start -> Working", GameState.Working, f.Loop.State);
        Interact(f, f.PickupPos);
        Interact(f, f.TargetAPos);
        Interact(f, f.TargetBPos);
        Eq("DayEnd", GameState.DayEnd, f.Loop.State);
        Press();
        Eq("new round goes straight to Working", GameState.Working, f.Loop.State);
        Eq("state events", "DayStart,Working,DayEnd,DayStart,Working", string.Join(",", f.States));
        Interact(f, f.PickupPos);
        Eq("pickup works in auto-started round", 2, f.Inventory.Count);
        ExitPlayMode();
    }

    // ------------------------------------------------------------------ D: similar address labels

    private static void D1_SimilarLabels()
    {
        EnterPlayMode();
        Fixture f = Fixture.Build(day: x => new List<DeliverySO> { x.P1 }); // only P1 -> A "ul. Kwiatowa 1"
        FakeEngine.Tick(0f);
        Press();
        Interact(f, f.PickupPos);
        Interact(f, f.TargetBPos); // B = "ul. Kwiatowa 12" (A's label is its prefix)
        Eq("at B: nothing delivered", 0, f.Completed.Count);
        Eq("at B: P1 still in the bag", "P1", Labels(f.Inventory.Carried));
        Interact(f, f.TargetAPos);
        Eq("at A: P1 delivered", "P1", Labels(f.Completed));
        Eq("day complete (goal 1)", GameState.DayEnd, f.Loop.State);
        ExitPlayMode();
    }

    private static void D2_IdenticalLabels()
    {
        EnterPlayMode();
        Fixture f = Fixture.Build(
            day: x => new List<DeliverySO> { x.P1 },
            addresses: x =>
            {
                Fixture.Set(x.AddrB, "displayName", "ul. Kwiatowa 1");
                Fixture.Set(x.AddrB, "addressId", "A");
            });
        FakeEngine.Tick(0f);
        Eq("labels really identical", f.AddrA.DisplayName + "|" + f.AddrA.AddressId, f.AddrB.DisplayName + "|" + f.AddrB.AddressId);
        Press();
        Interact(f, f.PickupPos);
        Interact(f, f.TargetBPos);
        Eq("at B (same text, other asset): nothing delivered", 0, f.Completed.Count);
        Interact(f, f.TargetAPos);
        Eq("at A: P1 delivered", "P1", Labels(f.Completed));
        ExitPlayMode();
    }

    private static void D3_BothCarried()
    {
        EnterPlayMode();
        Fixture f = Fixture.Build();
        FakeEngine.Tick(0f);
        Press();
        Interact(f, f.PickupPos);
        Interact(f, f.TargetBPos);
        Eq("at B: P2 delivered, P1 kept", "P2|P1", Labels(f.Completed) + "|" + Labels(f.Inventory.Carried));
        Interact(f, f.TargetAPos);
        Eq("at A: P1 delivered", "P2,P1", Labels(f.Completed));
        ExitPlayMode();
    }

    // ------------------------------------------------------------------ E: database <-> addresses

    private static void E1_DatabaseTypical()
    {
        EnterPlayMode();
        Fixture f = Fixture.Build();
        FakeEngine.Tick(0f);
        Eq("Goal = parcels in the day", 2, f.Loop.Goal);
        PlayFullDay(f);
        Eq("day completed by goal", GameState.DayEnd, f.Loop.State);
        Eq("stars", 3, f.Loop.StarRating);
        ExitPlayMode();
    }

    private static void E2_DatabaseNullSlot()
    {
        EnterPlayMode();
        Fixture f = Fixture.Build(day: x => new List<DeliverySO> { x.P1, null, x.P2 });
        FakeEngine.Tick(0f);
        Eq("Goal counts real parcels only", 2, f.Loop.Goal);
        PlayFullDay(f);
        Eq("both parcels delivered", "P1,P2", Labels(f.Completed));
        Eq("day completed by goal", GameState.DayEnd, f.Loop.State);
        Eq("stars", 3, f.Loop.StarRating);
        ExitPlayMode();
    }

    private static void E3_DatabaseDuplicate()
    {
        EnterPlayMode();
        Fixture f = Fixture.Build(day: x => new List<DeliverySO> { x.P1, x.P2, x.P2 });
        FakeEngine.Tick(0f);
        Eq("Goal counts P2 once", 2, f.Loop.Goal);
        PlayFullDay(f);
        Eq("pickup gave P2 once", 2, f.Picked.Count);
        Eq("day completed by goal", GameState.DayEnd, f.Loop.State);
        ExitPlayMode();
    }

    private static void E4_UnboundParcel()
    {
        EnterPlayMode();
        Fixture f = Fixture.Build(day: x => new List<DeliverySO> { x.P1, Fixture.Parcel("P3", null, DeliveryPriority.Normal) });
        FakeEngine.Tick(0f);
        Eq("unbound parcel is still a listed parcel (documented: destination may be null)", 2, f.Loop.Goal);
        Press();
        Interact(f, f.PickupPos);
        Interact(f, f.TargetAPos);
        Interact(f, f.TargetBPos);
        Eq("only P1 delivered", "P1", Labels(f.Completed));
        Eq("P3 stays in the bag", "P3", Labels(f.Inventory.Carried));
        FakeEngine.Tick(61f);
        Eq("P3 failed at day end", "P3", Labels(f.Failed));
        ExitPlayMode();
    }

    // ------------------------------------------------------------------ R: return to the pickup point

    private static Fixture StartWorking(int maxItems)
    {
        EnterPlayMode();
        Fixture f = Fixture.Build();
        Fixture.Set(f.Inventory, "maxItems", maxItems);
        FakeEngine.Tick(0f);
        Press(); // Working
        return f;
    }

    private static void R1_ReturnNothingDelivered()
    {
        Fixture f = StartWorking(0);
        Interact(f, f.PickupPos);
        Eq("first visit: bag", "P1,P2", Labels(f.Inventory.Carried));
        Interact(f, new Vector3(100f, 0f, 0f)); // walk away (nothing in range)
        Interact(f, f.PickupPos);
        Eq("return: bag unchanged", "P1,P2", Labels(f.Inventory.Carried));
        Eq("return: no new pickup events", 2, f.Picked.Count);
        ExitPlayMode();
    }

    private static void R2_ReturnAfterDelivery()
    {
        Fixture f = StartWorking(0);
        Interact(f, f.PickupPos);
        Interact(f, f.TargetAPos); // P1 delivered
        Interact(f, f.PickupPos);
        Eq("return: bag holds only the undelivered parcel", "P2", Labels(f.Inventory.Carried));
        Eq("return: no new pickup events", 2, f.Picked.Count);
        Interact(f, f.TargetAPos);
        Eq("no second delivery of P1", "P1", Labels(f.Completed));
        ExitPlayMode();
    }

    private static void R3_LimitedBagRefill()
    {
        Fixture f = StartWorking(1);
        Interact(f, f.PickupPos);
        Eq("first visit (limit 1): bag", "P1", Labels(f.Inventory.Carried));
        Interact(f, f.TargetAPos);
        Interact(f, f.PickupPos);
        Eq("return: next parcel issued", "P2", Labels(f.Inventory.Carried));
        Eq("pickup events in total", "P1,P2", Labels(f.Picked));
        Interact(f, f.TargetBPos);
        Eq("day completed", GameState.DayEnd, f.Loop.State);
        ExitPlayMode();
    }

    private static void R4_LimitedBagFull()
    {
        Fixture f = StartWorking(1);
        Interact(f, f.PickupPos);
        Interact(f, f.PickupPos); // return without delivering
        Eq("bag still P1 only", "P1", Labels(f.Inventory.Carried));
        Eq("pickup events", "P1", Labels(f.Picked));
        ExitPlayMode();
    }

    // ------------------------------------------------------------------ F: feedback after delivery

    private static Fixture StartWorkingLogged()
    {
        Fixture f = StartWorking(0);
        Fixture.Set(f.Service, "logActions", true);
        Interact(f, f.PickupPos);
        FakeEngine.Logs.Clear();
        return f;
    }

    private static string Effects() =>
        $"confetti={FakeEngine.Find("Confetti").Count} sounds={AudioSource.Played.Count}";

    private static void F1_CorrectPoint()
    {
        Fixture f = StartWorkingLogged();
        Interact(f, f.TargetAPos);
        Eq("effects", "confetti=1 sounds=1", Effects());
        Eq("confetti over cell (10,0) center + 0.7 m", "(10.5, 0.7, 0.5)", FakeEngine.Find("Confetti")[0].transform.position.ToString());
        Eq("sound at the same point", "(10.5, 0.7, 0.5)", AudioSource.Played[0].ToString());
        Eq("completed event", "P1", Labels(f.Completed));
        Eq("info log", "[Listonosz] Dostarczono 'P1' pod ul. Kwiatowa 1. (zaliczone: 1)", string.Join(" | ", FakeEngine.Logs));
        ExitPlayMode();
    }

    private static void F2_WrongPoint()
    {
        Fixture f = StartWorkingLogged();
        Interact(f, f.TargetAPos); // deliver P1 so only P2 (for B) is carried...
        FakeEngine.Logs.Clear();
        Interact(f, f.TargetAPos); // ...and come back to A: wrong point for P2
        Eq("effects (only the earlier P1 delivery)", "confetti=1 sounds=1", Effects());
        Eq("no completed/failed event", "P1|", Labels(f.Completed) + "|" + Labels(f.Failed));
        Eq("bag unchanged", "P2", Labels(f.Inventory.Carried));
        Eq("score unchanged (P1 only)", 115, f.Loop.Score);
        Eq("info log", "[Listonosz] Nie masz przesyłki na adres ul. Kwiatowa 1.", string.Join(" | ", FakeEngine.Logs));
        ExitPlayMode();
    }

    private static void F3_LastDeliveryAndAfter()
    {
        Fixture f = StartWorkingLogged();
        Interact(f, f.TargetAPos);
        Interact(f, f.TargetBPos);
        Eq("day ended by the last delivery", GameState.DayEnd, f.Loop.State);
        Eq("effects for both deliveries", "confetti=2 sounds=2", Effects());
        Eq("second confetti over cell (20,0)", "(20.5, 0.7, 0.5)", FakeEngine.Find("Confetti")[1].transform.position.ToString());
        FakeEngine.Logs.Clear();
        Interact(f, f.TargetBPos); // after DayEnd interactions are off
        Eq("after DayEnd: no new effects", "confetti=2 sounds=2", Effects());
        Eq("after DayEnd: no log", 0, FakeEngine.Logs.Count);
        ExitPlayMode();
    }

    // ------------------------------------------------------------------ S: channel subscriptions

    // Per loaded scene the harness compiles two completed-listeners (GameLoopManager, DeliveryFeedback)
    // and no picked/failed/state listeners (the UI that listens to those is not compiled here).
    private const string OneScene = "picked=0 completed=2 failed=0 state=0";
    private const string NoScene = "picked=0 completed=0 failed=0 state=0";

    private static Fixture LoadScene(Channels ch)
    {
        Fixture f = Fixture.Build(channels: ch);
        FakeEngine.Tick(0f);
        return f;
    }

    private static void S1_SceneReentry()
    {
        var ch = new Channels(); // channel assets outlive scenes
        EnterPlayMode();
        LoadScene(ch);
        Eq("scene 1 loaded", OneScene, ch.Census());
        ExitPlayMode(); // scene unload: every component gets OnDisable/OnDestroy
        Eq("after unload", NoScene, ch.Census());

        EnterPlayMode();
        Fixture f = LoadScene(ch);
        Eq("scene 2 loaded (not doubled)", OneScene, ch.Census());
        Press();
        Interact(f, f.PickupPos);
        Interact(f, f.TargetAPos);
        Eq("one delivery -> one effect", "confetti=1 sounds=1", Effects());
        Eq("one delivery -> scored once", 115, f.Loop.Score);
        ExitPlayMode();
    }

    private static void S2_DisableEnable()
    {
        var ch = new Channels();
        EnterPlayMode();
        Fixture f = LoadScene(ch);
        f.Feedback.gameObject.SetActive(false);
        Eq("feedback object inactive", "picked=0 completed=1 failed=0 state=0", ch.Census());
        Press();
        Interact(f, f.PickupPos);
        Interact(f, f.TargetAPos);
        Eq("delivery while inactive -> no effect", "confetti=0 sounds=0", Effects());
        f.Feedback.gameObject.SetActive(true);
        Eq("re-enabled", OneScene, ch.Census());
        Interact(f, f.TargetBPos);
        Eq("delivery after re-enable -> one effect", "confetti=1 sounds=1", Effects());
        ExitPlayMode();
        Eq("after unload", NoScene, ch.Census());
    }

    private static void S3_ManyReentries()
    {
        var ch = new Channels();
        var seen = new List<string>();
        for (int i = 0; i < 3; i++)
        {
            EnterPlayMode();
            LoadScene(ch);
            seen.Add(ch.Census());
            ExitPlayMode();
        }

        Eq("census on each load", OneScene + " | " + OneScene + " | " + OneScene, string.Join(" | ", seen));
        Eq("after last unload", NoScene, ch.Census());
    }

    // ------------------------------------------------------------------ M: build entry scene

    private const string SynthBuild = "private const string ScenePath = \"Assets/S/Main.unity\";";

    private static string SynthManifest(params (int enabled, string path, string guid)[] scenes)
    {
        var sb = new System.Text.StringBuilder("EditorBuildSettings:\n  m_Scenes:\n");
        foreach (var s in scenes) sb.Append($"  - enabled: {s.enabled}\n    path: {s.path}\n    guid: {s.guid}\n");
        return sb.ToString();
    }

    private static string SynthFiles(string path) =>
        path == "Assets/S/Main.unity" ? "scene" :
        path == "Assets/S/Main.unity.meta" ? "fileFormatVersion: 2\nguid: aaaa\n" :
        path == "Assets/S/Boot.unity" ? "scene" :
        path == "Assets/S/Boot.unity.meta" ? "fileFormatVersion: 2\nguid: bbbb\n" : null;

    private static void M1_SyntheticConsistent()
    {
        Eq("[Main]", "ok", BuildManifestCheck.Verdict(SynthManifest((1, "Assets/S/Main.unity", "aaaa")), SynthBuild, SynthFiles));
        Eq("[Boot disabled, Main]", "ok", BuildManifestCheck.Verdict(
            SynthManifest((0, "Assets/S/Boot.unity", "bbbb"), (1, "Assets/S/Main.unity", "aaaa")), SynthBuild, SynthFiles));
    }

    private static void M2_SyntheticMismatch()
    {
        Eq("[Boot, Main] -> player would start in Boot, MobileBuild in Main",
            "entry mismatch: manifest=Assets/S/Boot.unity MobileBuild=Assets/S/Main.unity",
            BuildManifestCheck.Verdict(SynthManifest((1, "Assets/S/Boot.unity", "bbbb"), (1, "Assets/S/Main.unity", "aaaa")), SynthBuild, SynthFiles));
        Eq("[] (nothing enabled)", "manifest has no enabled scene",
            BuildManifestCheck.Verdict(SynthManifest((0, "Assets/S/Main.unity", "aaaa")), SynthBuild, SynthFiles));
        Eq("[Main] with stale guid", "guid mismatch: manifest=cccc meta=aaaa",
            BuildManifestCheck.Verdict(SynthManifest((1, "Assets/S/Main.unity", "cccc")), SynthBuild, SynthFiles));
        Eq("MobileBuild points to a missing scene", "scene file missing: Assets/S/Gone.unity",
            BuildManifestCheck.Verdict(SynthManifest((1, "Assets/S/Gone.unity", "aaaa")),
                "const string ScenePath = \"Assets/S/Gone.unity\";", SynthFiles));
    }

    private static void L1_ShiftLogTrail()
    {
        // The emulator job in .github/workflows/android.yml plays one shift on the real APK and
        // waits for exactly these logcat lines, in this order. Keep the prefixes in sync.
        PlayerPrefs.DeleteAll();
        EnterPlayMode();
        Fixture f = Fixture.Build();
        FakeEngine.Logs.Clear();
        FakeEngine.Tick(0f);

        Press(); // briefing -> work
        Eq("state after tap", GameState.Working, f.Loop.State);
        Eq("one 'work started' line", 1, FakeEngine.Logs.FindAll(l => l.StartsWith("[Listonosz] Praca rozpoczeta")).Count);

        Press(); // a tap while working must not log a second start
        Eq("still one 'work started' line", 1, FakeEngine.Logs.FindAll(l => l.StartsWith("[Listonosz] Praca rozpoczeta")).Count);

        FakeEngine.Tick(61f); // the shift runs out with nothing delivered
        Eq("state after timeout", GameState.DayEnd, f.Loop.State);
        int start = FakeEngine.Logs.FindIndex(l => l.StartsWith("[Listonosz] Praca rozpoczeta"));
        int end = FakeEngine.Logs.FindIndex(l => l.StartsWith("[Listonosz] Koniec dnia."));
        Eq("'work started' logged before 'end of day'", true, start >= 0 && end > start);
        Eq("end of day line", "[Listonosz] Koniec dnia. Zaliczone: 0/2. Wynik: 0.", end >= 0 ? FakeEngine.Logs[end] : null);
        ExitPlayMode();
    }

    private static void M3_RepoManifest()
    {
        string manifest = BuildManifestCheck.ReadRepo("ProjectSettings/EditorBuildSettings.asset");
        string source = BuildManifestCheck.ReadRepo("Assets/_Project/Scripts/Editor/MobileBuild.cs");
        Eq("files found", true, manifest != null && source != null);
        Eq("entry scene", "Assets/_Project/Scenes/Playground.unity",
            BuildManifestCheck.EntryScene(BuildManifestCheck.ParseManifest(manifest))?.Path);
        Eq("MobileBuild.ScenePath", "Assets/_Project/Scenes/Playground.unity", BuildManifestCheck.MobileBuildScenePath(source));
        Eq("verdict", "ok", BuildManifestCheck.Verdict(manifest, source, BuildManifestCheck.ReadRepo));
    }

    // ------------------------------------------------------------------ G: day screens and summary

    private static void TapScreen() => InputAction.Simulate("<Pointer>/press");

    private static void G1_TapAdvanceGuard()
    {
        PlayerPrefs.DeleteAll();
        EnterPlayMode();
        Fixture f = Fixture.Build();
        FakeEngine.Tick(0f);

        TapScreen();
        Eq("tap at once on the briefing is ignored", GameState.DayStart, f.Loop.State);
        FakeEngine.Tick(0.5f);
        TapScreen();
        Eq("still ignored after 0.5 s", GameState.DayStart, f.Loop.State);
        FakeEngine.Tick(0.3f);
        Eq("CanAdvanceByTap after 0.8 s", true, f.Loop.CanAdvanceByTap);
        TapScreen();
        Eq("tap after 0.8 s starts work", GameState.Working, f.Loop.State);
        Eq("CanAdvanceByTap while working", false, f.Loop.CanAdvanceByTap);

        Interact(f, f.PickupPos);
        Interact(f, f.TargetAPos);
        Interact(f, f.TargetBPos);
        Eq("day ended by goal", GameState.DayEnd, f.Loop.State);
        TapScreen(); // a frantic tap from gameplay lands on the summary
        Eq("summary not skipped by an immediate tap", GameState.DayEnd, f.Loop.State);
        FakeEngine.Tick(1f);
        TapScreen();
        Eq("tap after the delay -> next briefing", GameState.DayStart, f.Loop.State);

        Press();
        Eq("Enter needs no delay", GameState.Working, f.Loop.State);
        ExitPlayMode();
    }

    private static void G2_MovementLock()
    {
        PlayerPrefs.DeleteAll();
        EnterPlayMode();
        Eq("unlocked before any day (scene without a loop moves freely)", false, MobileInput.MovementLocked);
        Fixture f = Fixture.Build();
        FakeEngine.Tick(0f);
        Eq("briefing: locked", true, MobileInput.MovementLocked);
        Press();
        Eq("working: unlocked", false, MobileInput.MovementLocked);
        FakeEngine.Tick(61f);
        Eq("summary: locked", true, MobileInput.MovementLocked);
        ExitPlayMode();
        EnterPlayMode();
        Eq("next play session starts unlocked", false, MobileInput.MovementLocked);
        ExitPlayMode();
    }

    private static void G3_ReportGoalReached()
    {
        PlayerPrefs.DeleteAll();
        EnterPlayMode();
        Fixture f = Fixture.Build();
        FakeEngine.Tick(0f);
        PlayFullDay(f);
        DayReport r = f.Loop.LastReport;
        Eq("goal reached", true, r.GoalReached);
        Eq("delivered/goal", "2/2", $"{r.Delivered}/{r.Goal}");
        Eq("breakdown base/time/combo", "250/30/25", $"{r.BaseScore}/{r.TimeBonus}/{r.ComboBonus}");
        Eq("breakdown adds up to the score", r.Score, r.BaseScore + r.TimeBonus + r.ComboBonus);
        Eq("score", 305, r.Score);
        Eq("longest streak", 2, r.MaxCombo);
        Eq("first day sets a new record", true, r.NewBest);
        Eq("stars", 3, r.Stars);
        Eq("nothing failed or undelivered", "0/0", $"{r.FailedInBag}/{r.Undelivered}");
        Eq("day label", "Dzień testowy", r.DayLabel);

        Press(); // next day
        Press(); // work
        Interact(f, f.PickupPos);
        Interact(f, f.TargetBPos); // only P2 (150 + 15)
        FakeEngine.Tick(61f);
        DayReport r2 = f.Loop.LastReport;
        Eq("weaker day: score", 165, r2.Score);
        Eq("weaker day: no new record", false, r2.NewBest);
        Eq("weaker day: record kept", 305, r2.BestScore);
        ExitPlayMode();
    }

    private static void G4_ReportTimeout()
    {
        PlayerPrefs.DeleteAll();
        EnterPlayMode();
        Fixture f = Fixture.Build();
        FakeEngine.Tick(0f);
        Press();
        Interact(f, f.PickupPos);
        Interact(f, f.TargetAPos);
        FakeEngine.Tick(61f);
        DayReport r = f.Loop.LastReport;
        Eq("goal not reached", false, r.GoalReached);
        Eq("delivered 1 of 2", "1/2", $"{r.Delivered}/{r.Goal}");
        Eq("P2 failed in the bag", 1, r.FailedInBag);
        Eq("undelivered", 1, r.Undelivered);
        Eq("time left", 0f, r.TimeLeft);
        Eq("stars", 1, r.Stars);
        Eq("summary headline", true, Listonosz.UI.DayScreenText.Summary(r).StartsWith("KONIEC DNIA - CZAS MINAL"));
        ExitPlayMode();
    }

    private static void G5_BriefingText()
    {
        PlayerPrefs.DeleteAll();
        EnterPlayMode();
        Fixture f = Fixture.Build();
        FakeEngine.Tick(0f);
        string b = Listonosz.UI.DayScreenText.Briefing(f.Loop.DayDatabase, f.Loop.Goal, f.Loop.DayDuration, f.Loop.BestScore);
        Eq("headline with day label", true, b.StartsWith("DZIEN PRACY - Dzień testowy\n"));
        Eq("goal and time", true, b.Contains("Cel: dostarcz 2 przesylki w 1:00."));
        Eq("no record yet", true, b.Contains("Rekord: jeszcze brak"));
        Eq("stop P1", true, b.Contains("- P1 -> ul. Kwiatowa 1\n"));
        Eq("stop P2 marked urgent", true, b.Contains("- P2 -> ul. Kwiatowa 12 [PILNE]"));
        Eq("controls hint", true, b.Contains(Listonosz.UI.DayScreenText.ControlsHint));
        Eq("ends with the start hint", true, b.EndsWith(Listonosz.UI.DayScreenText.StartHint));
        ExitPlayMode();

        EnterPlayMode();
        Fixture g = Fixture.Build(day: x =>
        {
            var list = new List<DeliverySO> { x.P1, null, x.P1 };
            for (int i = 3; i <= 9; i++) list.Add(Fixture.Parcel("P" + i, x.AddrA, DeliveryPriority.Low));
            list.Add(Fixture.Parcel("PX", null, DeliveryPriority.Normal));
            return list;
        });
        PlayerPrefs.SetInt("Listonosz.BestScore", 420);
        string b2 = Listonosz.UI.DayScreenText.Briefing(g.Loop.DayDatabase, 5, 300f, 420);
        Eq("record shown", true, b2.Contains("Rekord: 420 pkt"));
        Eq("5 -> 'przesylek', 300 s -> 5:00", true, b2.Contains("Cel: dostarcz 5 przesylek w 5:00."));
        Eq("9 unique stops: 6 listed + '3 wiecej'", true, b2.Contains("... i 3 wiecej"));
        Eq("duplicate P1 listed once", 1, b2.Split("- P1 ->").Length - 1);
        Eq("null slot not listed", false, b2.Contains("- \n"));
        Eq("no day data -> no stop list, still a goal line", true,
            Listonosz.UI.DayScreenText.Briefing(null, 1, 59.2f, 0).Contains("Cel: dostarcz 1 przesylke w 1:00."));
        ExitPlayMode();
    }

    private static void G6_SummaryText()
    {
        var win = new DayReport("Pon", 5, 5, 0, 1234, 600, 500, 134, 5, 1234, true, 3, 125f, 300f);
        string s = Listonosz.UI.DayScreenText.Summary(win);
        Eq("headline", true, s.StartsWith("KONIEC DNIA - CEL OSIAGNIETY!"));
        Eq("delivered line", true, s.Contains("Dostarczone: 5 / 5\n"));
        Eq("time left 2:05", true, s.Contains("Zostalo czasu: 2:05"));
        Eq("no undelivered line when all done", false, s.Contains("Niedostarczone"));
        Eq("breakdown", true, s.Contains("Za przesylki: 600\nPremia za czas: 500\nPremia za serie: 134 (najdluzsza seria: 5)"));
        Eq("new record flagged", true, s.Contains("WYNIK: 1234  - NOWY REKORD!"));
        Eq("stars", true, s.Contains("GWIAZDKI: ***"));
        Eq("ends with the next-day hint", true, s.EndsWith(Listonosz.UI.DayScreenText.NextDayHint));

        var lose = new DayReport("Wt", 5, 2, 1, 300, 200, 60, 40, 2, 1234, false, 1, 0f, 300f);
        string l = Listonosz.UI.DayScreenText.Summary(lose);
        Eq("undelivered with bag count", true, l.Contains("Niedostarczone: 3 (w tym w torbie: 1)"));
        Eq("no record flag", false, l.Contains("NOWY REKORD"));
        Eq("old record shown", true, l.Contains("REKORD: 1234"));
        Eq("no time-left line on timeout", false, l.Contains("Zostalo czasu"));

        Eq("plural forms 1,2,4,5,12,22,25,112",
            "przesylke,przesylki,przesylki,przesylek,przesylek,przesylki,przesylek,przesylek",
            string.Join(",", new[] { 1, 2, 4, 5, 12, 22, 25, 112 }.Select(Listonosz.UI.DayScreenText.Parcels)));
        Eq("clock 0 / -3 / 59.5 / 60 / 125", "0:00,0:00,1:00,1:00,2:05",
            string.Join(",", new[] { 0f, -3f, 59.5f, 60f, 125f }.Select(Listonosz.UI.DayScreenText.Clock)));
        Eq("stars clamp", "-,*,***", string.Join(",", new[] { -1, 1, 7 }.Select(Listonosz.UI.DayScreenText.Stars)));
    }

    private static void N1_Notices()
    {
        PlayerPrefs.DeleteAll();
        EnterPlayMode();
        Fixture f = Fixture.Build();
        var notices = new List<string>();
        f.Service.Notice += notices.Add;
        FakeEngine.Tick(0f);
        Press();
        Interact(f, f.TargetAPos); // nothing carried yet
        Interact(f, f.PickupPos);
        Interact(f, f.PickupPos);  // nothing new
        Interact(f, f.TargetAPos);
        Interact(f, f.TargetAPos); // wrong point for P2
        Eq("notices in order", string.Join(" | ", new[]
        {
            "Nie masz przesyłki na adres ul. Kwiatowa 1.",
            "Odebrano 2 przesyłek (w torbie: 2).",
            "Brak nowych przesyłek do odebrania.",
            "Dostarczono 'P1' pod ul. Kwiatowa 1. (zaliczone: 1)",
            "Nie masz przesyłki na adres ul. Kwiatowa 1.",
        }), string.Join(" | ", notices));
        ExitPlayMode();

        EnterPlayMode();
        Fixture g = Fixture.Build();
        var n2 = new List<string>();
        g.Service.Notice += n2.Add;
        Fixture.Set(g.Inventory, "maxItems", 1);
        FakeEngine.Tick(0f);
        Press();
        Interact(g, g.PickupPos);
        Interact(g, g.PickupPos);
        Eq("bag limit notices", "Odebrano 1 przesyłek — torba pełna (1). | Torba pełna — najpierw coś doręcz.", string.Join(" | ", n2));
        ExitPlayMode();
    }

    // ------------------------------------------------------------------ T: touch controls

    private const float W = 2000f; // screen width in px; left half < 1000

    private static void Frame(TouchRouter r, params (int id, TouchStage stage, float x, float y)[] touches)
    {
        r.BeginFrame();
        foreach (var t in touches) r.Feed(t.id, t.stage, new Vector2(t.x, t.y), W);
        r.EndFrame();
    }

    private static void T1_TouchJoystick()
    {
        EnterPlayMode();
        var r = new TouchRouter(140f);
        Frame(r, (1, TouchStage.Began, 300f, 400f));
        Eq("joystick active", true, MobileInput.JoystickActive);
        Eq("origin", "(300, 400)", MobileInput.OriginScreen.ToString());
        Eq("no move yet", "(0, 0)", MobileInput.Move.ToString());
        Frame(r, (1, TouchStage.Held, 370f, 400f));
        Eq("half radius right -> 0.5", "(0.5, 0)", MobileInput.Move.ToString());
        Frame(r, (1, TouchStage.Held, 300f, 120f));
        Eq("beyond radius -> capped at length 1", "(0, -1)", MobileInput.Move.ToString());
        Frame(r, (1, TouchStage.Held, 400f, 500f));
        Eq("diagonal beyond radius keeps direction", "(0.71, 0.71)", MobileInput.Move.ToString());
        Eq("no interaction from the left half", false, MobileInput.ConsumeInteract());
        Frame(r, (1, TouchStage.Ended, 400f, 500f));
        Eq("lift -> stop", "(0, 0) False", $"{MobileInput.Move} {MobileInput.JoystickActive}");
        Eq("touch id freed", -1, r.MoveTouchId);
        ExitPlayMode();
    }

    private static void T2_TouchTap()
    {
        EnterPlayMode();
        var r = new TouchRouter();
        Frame(r, (5, TouchStage.Began, 1500f, 300f));
        Frame(r, (5, TouchStage.Held, 1500f, 300f));
        Frame(r, (5, TouchStage.Ended, 1500f, 300f));
        Eq("one tap -> one interaction", true, MobileInput.ConsumeInteract());
        Eq("...and only one", false, MobileInput.ConsumeInteract());
        Eq("right half never moves", "(0, 0) False", $"{MobileInput.Move} {MobileInput.JoystickActive}");
        Frame(r, (6, TouchStage.Began, 1000f, 300f));
        Eq("exact middle counts as right half", true, MobileInput.ConsumeInteract());
        ExitPlayMode();
    }

    private static void T3_TouchSecondFinger()
    {
        EnterPlayMode();
        var r = new TouchRouter(100f);
        Frame(r, (1, TouchStage.Began, 200f, 200f));
        Frame(r, (1, TouchStage.Held, 250f, 200f), (2, TouchStage.Began, 600f, 600f));
        Eq("joystick stays with finger 1", 1, r.MoveTouchId);
        Eq("move from finger 1 only", "(0.5, 0)", MobileInput.Move.ToString());
        Frame(r, (1, TouchStage.Held, 250f, 200f), (2, TouchStage.Held, 900f, 600f), (3, TouchStage.Began, 1800f, 100f));
        Eq("move unchanged by finger 2", "(0.5, 0)", MobileInput.Move.ToString());
        Eq("tap with joystick held still interacts", true, MobileInput.ConsumeInteract());
        Frame(r, (2, TouchStage.Held, 900f, 600f));
        Eq("finger 1 vanished without 'Ended' -> released", "(0, 0) False -1", $"{MobileInput.Move} {MobileInput.JoystickActive} {r.MoveTouchId}");
        Frame(r, (2, TouchStage.Held, 900f, 600f));
        Eq("finger 2 (began while joystick taken) does not become the joystick", -1, r.MoveTouchId);
        ExitPlayMode();
    }

    private static void T4_BriefingTapDoesNotInteract()
    {
        PlayerPrefs.DeleteAll();
        EnterPlayMode();
        Fixture f = Fixture.Build();
        f.Player.transform.position = f.PickupPos; // player spawns inside the pickup radius
        var r = new TouchRouter();
        FakeEngine.Tick(1f); // briefing shown for 1 s

        // One real frame: the Input System fires "press" before any Update, then TouchControls, then DeliveryService.
        TapScreen();
        Frame(r, (1, TouchStage.Began, 1500f, 300f));
        FakeEngine.Tick(0f);
        Eq("tap closed the briefing", GameState.Working, f.Loop.State);
        Eq("...but picked nothing up", 0, f.Inventory.Count);
        Frame(r, (1, TouchStage.Held, 1500f, 300f));
        Frame(r, (1, TouchStage.Ended, 1500f, 300f));
        FakeEngine.Tick(0f);
        Eq("still nothing after the finger lifts", 0, f.Inventory.Count);

        Frame(r, (2, TouchStage.Began, 1500f, 300f));
        FakeEngine.Tick(0f);
        Eq("next tap picks up", 2, f.Inventory.Count);
        ExitPlayMode();
    }

    private static void T5_HeldJoystickAtDayEnd()
    {
        PlayerPrefs.DeleteAll();
        EnterPlayMode();
        Fixture f = Fixture.Build();
        var r = new TouchRouter(100f);
        FakeEngine.Tick(0f);
        Press();
        FakeEngine.Tick(0f); // the thumb lands one frame after the shift started
        Frame(r, (1, TouchStage.Began, 200f, 200f));
        Frame(r, (1, TouchStage.Held, 300f, 200f));
        Eq("walking", "(1, 0)", MobileInput.Move.ToString());
        FakeEngine.Tick(61f); // time runs out while the thumb is still on the joystick
        Eq("day ended", GameState.DayEnd, f.Loop.State);
        Frame(r, (1, TouchStage.Held, 300f, 200f));
        Eq("held thumb ignored on the summary", "(0, 0) False", $"{MobileInput.Move} {MobileInput.JoystickActive}");
        Frame(r, (1, TouchStage.Held, 350f, 250f));
        Eq("...also when it moves", "(0, 0)", MobileInput.Move.ToString());
        Frame(r, (1, TouchStage.Ended, 350f, 250f));
        Frame(r, (2, TouchStage.Began, 200f, 200f));
        Eq("a new touch after lifting works again", true, MobileInput.JoystickActive);
        ExitPlayMode();
    }

    // ------------------------------------------------------------------ helpers

    private static void PlayFullDay(Fixture f)
    {
        Press(); // DayStart -> Working
        Interact(f, f.PickupPos);
        Interact(f, f.TargetAPos);
        Interact(f, f.TargetBPos);
    }

    private static void Press() => InputAction.Simulate("<Keyboard>/enter");

    private static void Interact(Fixture f, Vector3 where)
    {
        f.Player.transform.position = where;
        FakeEngine.Tick(0f); // refresh interactable in range
        MobileInput.QueueInteract();
        FakeEngine.Tick(0f); // DeliveryService consumes the tap
    }

    /// <summary>Unity's play-mode entry: invoke [RuntimeInitializeOnLoadMethod] hooks in load order.
    /// Statics are NOT reset between sessions here — the stricter "domain reload disabled" case.</summary>
    private static void EnterPlayMode()
    {
        foreach (RuntimeInitializeLoadType phase in new[] { RuntimeInitializeLoadType.SubsystemRegistration, RuntimeInitializeLoadType.BeforeSceneLoad })
        {
            foreach (Type t in typeof(GameManager).Assembly.GetTypes())
            {
                foreach (MethodInfo m in t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    var attr = m.GetCustomAttribute<RuntimeInitializeOnLoadMethodAttribute>();
                    if (attr != null && attr.LoadType == phase) m.Invoke(null, null);
                }
            }
        }
    }

    private static void ExitPlayMode() => FakeEngine.Reset();

    private static int CountLogs(string fragment)
    {
        int n = 0;
        foreach (string l in FakeEngine.Logs) if (l != null && l.Contains(fragment)) n++;
        return n;
    }

    private static string Labels(IEnumerable<DeliverySO> items)
    {
        var l = new List<string>();
        foreach (DeliverySO d in items) l.Add(d.Label);
        return string.Join(",", l);
    }

    private static void Run(string name, Action test)
    {
        Console.WriteLine($"== {name}");
        try { test(); }
        catch (Exception e) { _failures++; _checks++; Console.WriteLine($"   EXCEPTION {e.GetType().Name}: {e.Message}"); FakeEngine.Reset(); }
    }

    private static void Eq<T>(string what, T expected, T actual)
    {
        _checks++;
        bool ok = EqualityComparer<T>.Default.Equals(expected, actual);
        if (!ok) _failures++;
        Console.WriteLine($"   [{(ok ? "ok" : "FAIL")}] {what}: expected={expected} observed={actual}");
    }

    private struct Snapshot
    {
        public GameState State; public int Completed, Score, Combo, Best, Bag; public float Time;

        public static Snapshot Of(Fixture f) => new Snapshot
        {
            State = f.Loop.State, Completed = f.Loop.CompletedCount, Score = f.Loop.Score, Combo = f.Loop.Combo,
            Best = f.Loop.BestScore, Bag = f.Inventory.Count, Time = f.Loop.TimeRemaining,
        };
    }

    /// <summary>Event channel assets. Shared between scene loads when passed to Build (assets outlive scenes).</summary>
    private sealed class Channels
    {
        public readonly DeliveryEventChannelSO Picked = ScriptableObject.CreateInstance<DeliveryEventChannelSO>();
        public readonly DeliveryEventChannelSO Done = ScriptableObject.CreateInstance<DeliveryEventChannelSO>();
        public readonly DeliveryEventChannelSO Fail = ScriptableObject.CreateInstance<DeliveryEventChannelSO>();
        public readonly GameStateEventChannelSO State = ScriptableObject.CreateInstance<GameStateEventChannelSO>();

        /// <summary>Observation only: game components (not test listeners) currently subscribed to the channel.</summary>
        public static int ComponentListeners(object channel)
        {
            FieldInfo fi = null;
            for (Type t = channel.GetType(); t != null && fi == null; t = t.BaseType)
                fi = t.GetField("OnEventRaised", BindingFlags.Instance | BindingFlags.NonPublic);
            var d = fi?.GetValue(channel) as Delegate;
            int n = 0;
            if (d != null) foreach (Delegate h in d.GetInvocationList()) if (h.Target is Component) n++;
            return n;
        }

        public string Census() =>
            $"picked={ComponentListeners(Picked)} completed={ComponentListeners(Done)} failed={ComponentListeners(Fail)} state={ComponentListeners(State)}";
    }

    /// <summary>Synthetic playground: pickup at x=0, target A at x=10, target B at x=20, 60 s day, goal = all (2).</summary>
    private sealed class Fixture
    {
        public GameObject Player;
        public PlayerInventory Inventory;
        public DeliveryService Service;
        public GameLoopManager Loop;
        public readonly List<string> States = new List<string>();
        public readonly List<DeliverySO> Picked = new List<DeliverySO>();
        public readonly List<DeliverySO> Failed = new List<DeliverySO>();
        public Vector3 PickupPos = new Vector3(0f, 0f, 0f);
        public Vector3 TargetAPos = new Vector3(10f, 0f, 0f);
        public Vector3 TargetBPos = new Vector3(20f, 0f, 0f);

        public DeliverySO P1, P2;
        public AddressPointSO AddrA, AddrB;
        public readonly List<DeliverySO> Completed = new List<DeliverySO>();
        public DeliveryFeedback Feedback;
        public Channels Ch;

        /// <summary><paramref name="day"/> (optional) builds the day list from (fixture with P1/P2/AddrA/AddrB set).</summary>
        public static Fixture Build(bool autoStartWork = false, Func<Fixture, List<DeliverySO>> day = null,
            Action<Fixture> addresses = null, Channels channels = null)
        {
            var f = new Fixture();
            f.Ch = channels ?? new Channels();
            var chPicked = f.Ch.Picked;
            var chDone = f.Ch.Done;
            var chFail = f.Ch.Fail;
            var chState = f.Ch.State;
            chPicked.OnEventRaised += d => f.Picked.Add(d);
            chFail.OnEventRaised += d => f.Failed.Add(d);
            chState.OnEventRaised += s => f.States.Add(s.ToString());

            chDone.OnEventRaised += d => f.Completed.Add(d);
            var addrA = f.AddrA = Address("A", "ul. Kwiatowa 1");
            var addrB = f.AddrB = Address("B", "ul. Kwiatowa 12");
            Set(addrA, "cell", new Vector2Int(10, 0)); // grid: origin 0, cell 1 m -> target A sits in cell (10,0)
            Set(addrB, "cell", new Vector2Int(20, 0));
            addresses?.Invoke(f);
            var p1 = f.P1 = Parcel("P1", addrA, DeliveryPriority.Normal);
            var p2 = f.P2 = Parcel("P2", addrB, DeliveryPriority.High);
            var db = ScriptableObject.CreateInstance<DeliveryDatabaseSO>();
            Set(db, "dayLabel", "Dzień testowy");
            Set(db, "deliveries", day != null ? day(f) : new List<DeliverySO> { p1, p2 });

            // Player: inventory + service. Serialized refs are set before Awake/OnEnable matter,
            // mirroring the scene asset; channels are only read at runtime so late assignment is fine.
            f.Player = new GameObject("Player");
            f.Service = f.Player.AddComponent<DeliveryService>();
            f.Inventory = f.Player.GetComponent<PlayerInventory>();
            Set(f.Service, "onPickedUp", chPicked);
            Set(f.Service, "onCompleted", chDone);
            Set(f.Service, "onFailed", chFail);
            Set(f.Service, "logActions", false);

            Place<DeliveryPickupPoint>("Pickup", f.PickupPos, c => Set(c, "database", db));
            Place<DeliveryTarget>("TargetA", f.TargetAPos, c => Set(c, "address", addrA));
            Place<DeliveryTarget>("TargetB", f.TargetBPos, c => Set(c, "address", addrB));

            // GameLoopManager subscribes to channels in OnEnable, so wire fields before enabling:
            var loopGo = new GameObject("GameLoop");
            f.Loop = AddWired<GameLoopManager>(loopGo, l =>
            {
                Set(l, "dayDatabase", db);
                Set(l, "dailyGoal", 0);
                Set(l, "dayDurationSeconds", 60f);
                Set(l, "autoStartWork", autoStartWork);
                Set(l, "onCompleted", chDone);
                Set(l, "onStateChanged", chState);
                Set(l, "deliveryService", f.Service);
            });

            var grid = ScriptableObject.CreateInstance<Listonosz.Grid.GridConfig>();
            Set(grid, "cellSize", 1f);
            var systemsGo = new GameObject("Systemy");
            f.Feedback = AddWired<DeliveryFeedback>(systemsGo, c =>
            {
                Set(c, "onCompleted", chDone);
                Set(c, "gridConfig", grid);
            });
            FakeEngine_Invoke(f.Feedback, "Awake"); // grid is read in Awake
            return f;
        }

        private static T AddWired<T>(GameObject go, Action<T> wire) where T : MonoBehaviour, new()
        {
            T c = go.AddComponent<T>();
            // Unity deserializes fields before Awake/OnEnable; emulate by re-running OnEnable after wiring.
            FakeEngine_Invoke(c, "OnDisable");
            wire(c);
            FakeEngine_Invoke(c, "OnEnable");
            return c;
        }

        private static void Place<T>(string name, Vector3 pos, Action<T> wire) where T : MonoBehaviour, new()
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            wire(go.AddComponent<T>());
        }

        internal static AddressPointSO Address(string id, string display)
        {
            var a = ScriptableObject.CreateInstance<AddressPointSO>();
            Set(a, "addressId", id);
            Set(a, "displayName", display);
            return a;
        }

        internal static DeliverySO Parcel(string label, AddressPointSO to, DeliveryPriority prio)
        {
            var d = ScriptableObject.CreateInstance<DeliverySO>();
            Set(d, "id", label);
            Set(d, "label", label);
            Set(d, "destination", to);
            Set(d, "priority", prio);
            return d;
        }

        private static void FakeEngine_Invoke(object target, string method) =>
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(target, null);

        /// <summary>Inspector/serialization adapter: assigns a [SerializeField] private field.</summary>
        internal static void Set(object target, string field, object value)
        {
            FieldInfo fi = target.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                           ?? throw new MissingFieldException(target.GetType().Name, field);
            fi.SetValue(target, value);
        }
    }
}
