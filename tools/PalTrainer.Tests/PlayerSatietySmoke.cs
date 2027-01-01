namespace TrainerMenuExternal;

internal static class PlayerSatietySmoke
{
    private sealed class FakeStomach(SatietyReading initial) : ISatietySource
    {
        internal SatietyReading Value = initial;
        internal int Reads, Fills;
        internal bool Reject, KeepHunger, DisconnectOnFill, Disconnected;

        public bool TryRead(out SatietyReading reading)
        {
            Reads++;
            reading = Value;
            return !Disconnected;
        }

        public bool TryFill(float maximum)
        {
            Fills++;
            if (Reject) return false;
            if (maximum != Value.Maximum || maximum < Value.Current)
                throw new Exception("invalid satiety target");
            Value = new(maximum, maximum, KeepHunger ? Value.HungerType : (byte)0);
            Disconnected = DisconnectOnFill;
            return true;
        }
    }

    internal static void Run()
    {
        static bool Recover(FakeStomach stomach) => PlayerSatiety.Recover(stomach, 0.01f, out _);
        foreach (byte state in new byte[] { 1, 2 })
        {
            var stale = new FakeStomach(new(100, 100, state));
            if (!Recover(stale) || stale.Fills != 1 || stale.Value.HungerType != 0)
                throw new Exception("full bar with active hunger");
            if (!Recover(stale) || stale.Fills != 1)
                throw new Exception("unnecessary repeat");
            var stuck = new FakeStomach(new(0, 100, state)) { KeepHunger = true };
            if (Recover(stuck) || stuck.Fills != 1)
                throw new Exception("unconfirmed hunger reported as recovered");
        }

        foreach (var invalid in new SatietyReading[] {
            new(float.NaN, 100, 0), new(-1, 100, 0), new(50, 0, 0), new(1, float.PositiveInfinity, 0),
            new(100, 100, 3), new(110, 100, 1) })
        {
            var source = new FakeStomach(invalid);
            if (Recover(source) || source.Fills != 0) throw new Exception("invalid satiety write");
        }

        var boosted = new FakeStomach(new(125, 100, 0));
        if (!Recover(boosted) || boosted.Fills != 0) throw new Exception("lost bonus");
        var lost = new FakeStomach(new(1, 100, 2)) { DisconnectOnFill = true };
        if (Recover(lost)) throw new Exception("player lost during update");
        var controller = new PlayerSatiety();
        var player = new FakeStomach(new(84, 100, 0));
        controller.Maintain(player, false, 0);
        if (player.Reads != 0) throw new Exception("disabled satiety accessed");
        controller.Maintain(player, true, 0);
        if (player.Fills != 1 || player.Value.Current != 100) throw new Exception("initial refill");
        player.Value = new(99.9f, 100, 0);
        for (int ms = 250; ms <= 2000; ms += 250) controller.Maintain(player, true, ms);
        if (player.Reads != 3 || player.Fills != 1) throw new Exception("satiety loop frequency");
        player.Value = new(99, 100, 0);
        controller.Maintain(player, true, 4000);
        if (player.Fills != 2) throw new Exception("missed refill");
        for (int i = 0; i < 50; i++) controller.Maintain(player, i % 2 == 0, 4100 + i);
        if (player.Fills != 2 || player.Value.Current != 100) throw new Exception("toggle rollback");
        player.Value = new(100, 100, 2);
        player.Reject = true;
        controller.Maintain(player, true, 5000);
        controller.Maintain(player, true, 9750);
        if (controller.Warning is null || player.Fills != 3) throw new Exception("rejection backoff");
        player.Reject = false;
        controller.Maintain(player, true, 10000);
        if (controller.Warning is not null || player.Fills != 4 || player.Value.HungerType != 0)
            throw new Exception("stale warning or missed retry");
        controller.Reset();
        var next = new FakeStomach(new(15, 150, 1));
        controller.Maintain(next, true, 10001);
        if (next.Value.Current != 150 || player.Fills != 4) throw new Exception("new session");
        Console.WriteLine("Player satiety, starvation, invalid readings, toggles and session reset OK");
    }
}
