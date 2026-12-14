using System;
using System.Reflection;
using Gust;

internal static class Program
{
    private static readonly Controls Jump = new Controls { Jump = true };
    private static readonly Controls Guard = new Controls { Guard = true };
    private static readonly Controls Light = new Controls { Light = true };
    private static readonly Controls Heavy = new Controls { Heavy = true };
    private static readonly Controls Right = new Controls { Move = 1 };
    private static readonly Controls Drop = new Controls { Drop = true };

    private static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }

    private static bool Has(Match m, int i, Signal flag) => (m.Events[i] & flag) == flag;

    private static void Run(Match m, int ticks, Controls a = default, Controls b = default)
    {
        for (int t = 0; t < ticks; t++) m.Step(a, b);
    }

    private static Match Close()
    {
        var m = new Match();
        m.Players[0].X = -0.7f;
        m.Players[1].X = 0.7f;
        return m;
    }

    private static void Opening()
    {
        var m = new Match();
        Check(m.Tick == 0 && m.Winner == -1 && m.HitStop == 0, "clock");
        Check(m.Events.Length == 2 && m.Players.Length == 2, "array lengths");
        foreach (Fighter p in m.Players)
            Check(p.Grounded && p.Y == 0 && p.Stocks == 3 && p.Damage == 0 &&
                  p.State == ActionState.Idle, "spawn");
        Run(m, 10, Right, Right);
        Check(m.Players[0].VX > m.Players[1].VX && m.Players[1].VX > 0, "run speeds");
    }

    private static void Jumps()
    {
        var m = new Match();
        Fighter p = m.Players[0];
        m.Step(Jump, default);
        Check(Has(m, 0, Signal.Jump) && !p.Grounded && p.VY > 0, "jump");
        Run(m, 15, Jump);
        Check(m.Events[0] == Signal.None && p.VY < 10, "held jump retrigger");
        m.Step(default, default);
        m.Step(Jump, default);
        Check(Has(m, 0, Signal.Jump) && p.VY > 15, "double");
        m.Step(default, default);
        m.Step(Jump, default);
        Check(!Has(m, 0, Signal.Jump), "triple");
        Run(m, 90, Jump);
        Check(p.Grounded && p.State == ActionState.Idle, "held over landing");
    }

    private static void Platforms()
    {
        foreach (float x in new[] { -5.3f, -3.7f, -2.1f, 2.1f, 3.7f, 5.3f })
        {
            var m = new Match();
            Fighter p = m.Players[0];
            p.X = x;
            m.Step(Jump, default);
            Run(m, 20);
            Check(p.Y > Match.Shelf && !p.Grounded, "rise through");
            Run(m, 24);
            Check(p.Y == Match.Shelf && p.Grounded, "shelf " + x);
            Run(m, 30, Drop);
            Check(p.Y == 0 && p.Grounded, "drop through only upper");
        }
        foreach (float x in new[] { -7f, -5.31f, -2.09f, 0f, 2.09f, 5.31f, 7f })
        {
            var m = new Match();
            m.Players[0].X = x;
            Run(m, 55, Jump);
            Check(m.Players[0].Grounded && m.Players[0].Y == 0, "main " + x);
        }
    }

    private static void Spacing()
    {
        var m = new Match();
        Run(m,60,Right,new Controls { Move=-1 });
        var a = m.Players[0];
        var b = m.Players[1];
        Check(b.X - a.X >= 1.27f, "runners must not merge");
        Run(m,13,new Controls { Guard=true, Move=1 });
        Check(a.X > b.X, "dodge should cross sides");
        m = new Match();
        Run(m,45, Jump,Jump);
        foreach (var p in m.Players) Check(p.Grounded && p.Y==Match.Shelf, "both can reach the upper lane");
        m = new Match();
        m.Players[0].X = 2.6f;
        m.Players[0].Y = Match.Shelf;
        Run(m,15,default,Heavy);
        Check(Has(m,0,Signal.Hit) && m.Players[0].VY > 0, "MICA uppercut reaches the upper lane");
    }

    private static void Grace()
    {
        var m = new Match();
        Fighter p = m.Players[0];
        p.X = 6.99f;
        Run(m, 5, Right);
        Check(!p.Grounded, "walk off");
        var late = m.Clone();
        late.Step(default, default);
        foreach (Match game in new[] { m, late })
        {
            game.Step(Jump, default);
            Check(Has(game, 0, Signal.Jump), "first jump");
            game.Step(default, default);
            game.Step(Jump, default);
            Check(Has(game, 0, Signal.Jump) == (game == m), "coyote budget");
        }
        m = new Match();
        p = m.Players[0];
        p.Grounded = false;
        p.Y = 0.05f;
        p.VY = -5;
        p.AirJump = false;
        m.Step(Jump, default);
        Check(Has(m, 0, Signal.Land), "land");
        m.Step(default, default);
        Check(Has(m, 0, Signal.Jump), "landing buffer");
    }

    private static void BufferEdges()
    {
        // A six-frame buffer includes the press frame and the first actionable frame.
        foreach (int frame in new[] { 11, 12 })
        {
            var m = new Match();
            m.Step(Light, default);
            Run(m, frame - 2);
            m.Step(Heavy, default);
            Run(m, 17 - frame);
            Check((m.Players[0].State == ActionState.Heavy) == (frame == 12), "queue at " + frame);
        }
        var trade = Close();
        Run(trade, 4, Light);
        trade.Step(Jump, default);
        Run(trade, 3);
        Check(trade.Players[0].JumpBuffer == 6, "input lost during hitstop");
        Run(trade, 6);
        Check(trade.Players[0].JumpBuffer == 0, "stale jump");
    }

    private static void CpuRecovery()
    {
        for (int i = 0; i < 2; i++)
        {
            var m = new Match();
            Fighter p = m.Players[i];
            p.X = i == 0 ? -8.6f : 8.6f;
            p.Grounded = p.AirJump = false;
            p.Y = -0.45f;
            bool dashed = false;
            for (int t = 0; t < 75 && !p.Grounded; t++)
            {
                m.Step(i == 0 ? m.Cpu(0) : default, i == 1 ? m.Cpu(1) : default);
                dashed |= Has(m, i, Signal.Dodge);
            }
            Check(dashed && p.Grounded && p.Stocks == 3, "CPU recovery " + i);
        }
    }

    private static void Dodge()
    {
        var m = new Match();
        Fighter p = m.Players[0];
        p.X = 8.5f;
        p.Y = -0.8f;
        p.Grounded = false;
        var recover = new Controls { Move = -1, Guard = true };
        m.Step(recover, default);
        Check(Has(m, 0, Signal.Dodge) && p.Invincible > 0 && p.VY > 0, "air dash");
        Run(m, 10);
        Check(p.X < 7 && p.Y > 0 && p.Invincible == 0, "cross lip");
        Run(m, 7);
        m.Step(recover, default);
        Check(!Has(m, 0, Signal.Dodge) && !p.Grounded, "second dash");
        Run(m, 40);
        Check(p.Grounded && p.Stocks == 3, "recover");

        m = Close();
        Run(m, 6, Light, recover);
        Check(m.Players[1].State == ActionState.Dodge && m.Players[1].Damage == 0, "roll i-frames");
    }

    private static void Moves()
    {
        for (int i = 0; i < 4; i++)
        {
            int attacker = i / 2;
            int victim = 1 - attacker;
            int start = new[] { 4, 12, 5, 15 }[i];
            int damage = new[] { 6, 14, 8, 17 }[i];
            Controls input = i % 2 == 0 ? Light : Heavy;
            Controls a = attacker == 0 ? input : default, b = attacker == 1 ? input : default;
            var m = Close();
            Run(m, start - 1, a, b);
            Fighter p = m.Players[victim];
            Check(p.Damage == 0, "early hit");
            m.Step(a, b);
            Check(m.Events[attacker] == Signal.Swing && m.Events[victim] == Signal.Hit, "contact " + i);
            Check(p.Damage == damage && p.State == ActionState.Stun && p.VY > 0 &&
                  Math.Sign(p.VX) == m.Players[attacker].Face, "launch");
            float x = p.X;
            int stop = m.HitStop;
            Check(stop == (i % 2 == 0 ? 4 : 7), "stop length");
            Run(m, stop, a, b);
            Check(m.HitStop == 0 && p.X == x && p.Frame == 0 && m.Events[victim] == 0, "freeze");
            for (int t = 0; t < 65; t++)
            {
                m.Step(a, b);
                Check(!Has(m, attacker, Signal.Swing) && p.Damage == damage, "repeat");
            }
        }
        var high = Close();
        high.Players[1].Damage = 100;
        Run(high, 12, Heavy);
        Check(high.Players[1].VX > 30, "scaling");
        Run(high, 60);
        Check(high.Players[1].Stocks == 2, "launch KO");
    }

    private static void Trades()
    {
        var m = Close();
        m.Step(default, Light);
        Run(m, 4, Light);
        Check(m.Players[0].Damage == 8 && m.Players[1].Damage == 6 && m.HitStop == 4, "trade");
        for (int i = 0; i < 2; i++)
            Check(Has(m, i, Signal.Hit | Signal.Swing) && m.Players[i].State == ActionState.Stun, "trade flags");
        m = Close();
        Run(m, 5, Light, Light);
        Check(m.Players[0].Damage == 0 && m.Players[1].Damage == 6, "interrupt slower move");
    }

    private static void Shield()
    {
        var m = Close();
        Run(m, 4, Light, Guard);
        Check(m.Events[1] == Signal.Block && m.Players[1].Damage == 0 && m.HitStop == 3, "block");
        Run(m, 11);
        Check(m.Players[1].State == ActionState.Guard, "block lock");
        m.Step(default, default);
        Check(m.Players[1].State == ActionState.Idle, "unlock");
        m = Close();
        Run(m, 75, default, Guard);
        Run(m, 12, Heavy, Guard);
        Check(Has(m, 1, Signal.Block | Signal.Hit) && m.Players[1].Damage == 6 &&
              m.Players[1].State == ActionState.Stun, "heavy breaks shield");
        m = new Match();
        Run(m, 180, Guard);
        Check(m.Players[0].State == ActionState.Stun, "shield expires");
    }

    private static void Respawns()
    {
        var m = new Match();
        Fighter p = m.Players[0];
        p.Y = -6.6f;
        p.Damage = 55;
        m.Step(default, default);
        Check(p.Stocks == 2 && p.Respawn == 60 && p.State == ActionState.Out && Has(m, 0, Signal.KO), "KO");
        Run(m, 59, Light);
        Check(p.Respawn == 1 && p.Stocks == 2 && m.Events[0] == 0, "out");
        m.Step(Light, default);
        Check(p.Invincible == 90 && p.Damage == 0 && p.State == ActionState.Air, "spawn grace");
        Run(m, 40, Light);
        Check(p.Grounded && p.State == ActionState.Idle, "held across respawn");
        m.Players[1].X = p.X + 1.2f;
        Run(m, 8, default, Light);
        Check(p.Damage == 0 && p.Invincible > 0, "spawn protected");
        m.Step(Heavy, default);
        Check(p.Invincible == 0, "spawn grace ends");
        p.Stocks = 1;
        p.X = -13;
        m.Step(default, default);
        int tick = m.Tick;
        Check(m.Winner == 1 && p.Stocks == 0, "final KO");
        m.Step(default, default);
        Check(m.Tick == tick && m.Events[0] == 0, "finished");
        m = new Match();
        m.Players[0].Stocks = m.Players[1].Stocks = 1;
        m.Players[0].Y = 13;
        m.Players[1].X = 13;
        m.Step(default, default);
        Check(m.Winner == 2 && Has(m, 0, Signal.KO) && Has(m, 1, Signal.KO), "double KO");
    }

    private static void Timeout()
    {
        var m = new Match();
        Run(m, 8999);
        Check(m.Winner == -1, "early timeout");
        var less = m.Clone();
        less.Players[0].Damage = 1;
        var stock = less.Clone();
        stock.Players[1].Stocks--;
        Run(m, 1);
        Run(less, 1);
        Run(stock, 1);
        Check(m.Tick == 9000 && m.Winner == 2 && less.Winner == 1 && stock.Winner == 0, "clock rules");
    }

    private static void Same(Match m, Match n)
    {
        Check(m.Tick == n.Tick && m.Winner == n.Winner && m.HitStop == n.HitStop, "desync");
        for (int i = 0; i < 2; i++)
        {
            Check(m.Events[i] == n.Events[i] && m.Cpu(i).Equals(n.Cpu(i)), "plan or signal");
            foreach (FieldInfo field in typeof(Fighter).GetFields(BindingFlags.Public |
                BindingFlags.Instance | BindingFlags.NonPublic))
                if (!Equals(field.GetValue(m.Players[i]), field.GetValue(n.Players[i])))
                    throw new Exception("desync " + m.Tick + " " + field.Name);
        }
    }

    private static void Replay()
    {
        var m = Close();
        Run(m, 4, Light);
        var n = m.Clone();
        Check(m.Events != n.Events && m.Players != n.Players &&
              m.Players[0] != n.Players[0] && m.Players[1] != n.Players[1], "shallow clone");
        Same(m, n);
        for (int t = 0; t < 900; t++)
        {
            m.Cpu(0);
            m.Cpu(1);
            m.Step(m.Cpu(0), m.Cpu(1));
            n.Step(n.Cpu(0), n.Cpu(1));
            Same(m, n);
        }
        n.Players[0].X++;
        Check(m.Players[0].X != n.Players[0].X, "alias");
    }

    private static void Computers()
    {
        var m = new Match();
        int hits = 0;
        while (m.Winner == -1 && m.Tick < 9000)
        {
            m.Step(m.Cpu(0), m.Cpu(1));
            for (int i = 0; i < 2; i++) if (Has(m, i, Signal.Hit)) hits++;
        }
        Console.WriteLine($"CPU duel: tick={m.Tick} winner={m.Winner} hits={hits} stocks={m.Players[0].Stocks}/{m.Players[1].Stocks}");
        Check(hits > 5 && m.Winner >= 0 && m.Tick < 9000, "CPU duel stalled");
        for (int i = 0; i < 2; i++)
        {
            m = new Match();
            for (int t = 0; t < 3600 && m.Winner == -1; t++)
                m.Step(i == 0 ? m.Cpu(0) : default, i == 1 ? m.Cpu(1) : default);
            Console.WriteLine($"CPU {i} vs idle: tick={m.Tick} stocks={m.Players[0].Stocks}/{m.Players[1].Stocks}");
            Check(m.Players[1 - i].Stocks < 3, "CPU cannot pressure idle " + i);
        }
    }

    public static int Main()
    {
        Action[] tests = { Opening, Jumps, Platforms, Spacing, Grace, Dodge, Moves, Trades, Shield,
                           Respawns, Timeout, Replay, BufferEdges, CpuRecovery, Computers };
        int failures = 0;
        foreach (Action test in tests)
        {
            try { test(); Console.WriteLine("PASS " + test.Method.Name); }
            catch (Exception e) { failures++; Console.Error.WriteLine("FAIL " + test.Method.Name + ": " + e.Message); }
        }
        Console.WriteLine($"{tests.Length - failures}/{tests.Length} passed");
        return failures == 0 ? 0 : 1;
    }
}
