using System;

namespace Gust
{
    public enum ActionState { Idle, Run, Air, Light, Heavy, Guard, Dodge, Stun, Out }

    [Flags]
    public enum Signal
    {
        None = 0, Jump = 1, Land = 2, Swing = 4, Hit = 8, Block = 16, KO = 32, Dodge = 64
    }

    public struct Controls
    {
        public int Move;
        public bool Jump, Light, Heavy, Guard, Drop;
    }

    public sealed class Fighter
    {
        public float X, Y, VX, VY, Damage;
        public int Face, Stocks, Invincible, Frame, Respawn;
        public bool Grounded;
        public ActionState State;

        internal Controls Held;
        internal int JumpBuffer, AttackBuffer, GuardBuffer, DropBuffer, Coyote;
        internal bool HeavyQueued, AirJump, AirDodge, Connected, AerialDash;
        internal int StunFrames, Shield, BlockLock;

        internal Fighter Copy() => (Fighter)MemberwiseClone();

        internal void Spawn(int index, bool initial)
        {
            Face = index == 0 ? 1 : -1;
            X = -Face * (initial ? 3.2f : 1.4f);
            Y = initial ? 0 : 4.6f;
            VX = VY = Damage = 0;
            Grounded = initial;
            State = initial ? ActionState.Idle : ActionState.Air;
            Invincible = initial ? 0 : 90;
            Frame = Respawn = Coyote = BlockLock = StunFrames = 0;
            AirJump = AirDodge = true;
            Connected = AerialDash = HeavyQueued = false;
            Shield = Match.FullShield;
            ClearBuffers();
        }

        internal void ClearBuffers() => JumpBuffer = AttackBuffer = GuardBuffer = DropBuffer = 0;

        // Sample even during a freeze. A button held across a KO needs a fresh press.
        internal void Sample(Controls input)
        {
            input.Move = Math.Sign(input.Move);
            if (State != ActionState.Out)
            {
                if (input.Jump && !Held.Jump) JumpBuffer = 6;
                if (input.Drop && !Held.Drop) DropBuffer = 6;
                if (input.Guard && !Held.Guard) GuardBuffer = 6;
                bool heavy = input.Heavy && !Held.Heavy;
                if (heavy || (input.Light && !Held.Light))
                {
                    HeavyQueued = heavy;
                    AttackBuffer = 6;
                }
            }
            Held = input;
        }

        internal void AgeBuffers()
        {
            if (JumpBuffer > 0) JumpBuffer--;
            if (AttackBuffer > 0) AttackBuffer--;
            if (GuardBuffer > 0) GuardBuffer--;
            if (DropBuffer > 0) DropBuffer--;
        }
    }

    public sealed partial class Match
    {
        public Fighter[] Players { get; private set; }
        public Signal[] Events { get; private set; }
        public int Tick { get; private set; }
        public int Winner { get; private set; } = -1;
        public int HitStop { get; private set; }

        private const int Limit = 150 * 60;
        internal const int FullShield = 180;
        internal const float Edge = 7f, Shelf = 3.1f;

        public Match()
        {
            Players = new[] { new Fighter { Stocks = 3 }, new Fighter { Stocks = 3 } };
            Events = new Signal[2];
            for (int i = 0; i < 2; i++) Players[i].Spawn(i, true);
            PlanComputers();
        }

        public Match Clone()
        {
            var copy = (Match)MemberwiseClone();
            copy.Players = new[] { Players[0].Copy(), Players[1].Copy() };
            copy.Events = (Signal[])Events.Clone();
            return copy;
        }

        public void Step(Controls a, Controls b)
        {
            Events[0] = Events[1] = Signal.None;
            if (Winner != -1) return;
            Tick++;
            Players[0].Sample(a);
            Players[1].Sample(b);
            if (HitStop > 0)
            {
                HitStop--;
            }
            else
            {
                float separation = Players[1].X - Players[0].X;
                Advance(0, separation);
                Advance(1, -separation);
                SeparateRunners(separation);
                // Both contacts must survive even when the first hit interrupts its victim.
                Contact first = CheckContact(0);
                Contact second = CheckContact(1);
                Resolve(0, first);
                Resolve(1, second);
                CheckOut(0);
                CheckOut(1);
                PlanComputers();
            }

            Fighter p = Players[0], q = Players[1];
            if (p.Stocks == 0 || q.Stocks == 0 || Tick >= Limit)
            {
                int score = p.Stocks.CompareTo(q.Stocks);
                if (score == 0 && p.Stocks > 0) score = q.Damage.CompareTo(p.Damage);
                Winner = score > 0 ? 0 : score < 0 ? 1 : 2;
            }
        }

        private void CheckOut(int i)
        {
            Fighter p = Players[i];
            if (p.State == ActionState.Out ||
                (Math.Abs(p.X) <= 12.5f && p.Y >= -6.5f && p.Y <= 12f)) return;
            p.Stocks--;
            p.State = ActionState.Out;
            p.Frame = p.Invincible = 0;
            p.Respawn = p.Stocks > 0 ? 60 : 0;
            p.VX = p.VY = p.Damage = 0;
            p.Grounded = false;
            p.ClearBuffers();
            Events[i] |= Signal.KO;
        }

        internal static bool OnShelf(float x) => Math.Abs(x) >= 2.1f && Math.Abs(x) <= 5.3f;

        // Grounded pilots hold their lane. Jumps and rolls can cross sides.
        // Split the correction, then shift the pair together at a platform edge.
        void SeparateRunners(float before)
        {
            var a = Players[0];
            var b = Players[1];
            const float gap = 1.28f;
            if (!a.Grounded || !b.Grounded || a.Y != b.Y || Math.Abs(a.X - b.X) >= gap ||
                a.State == ActionState.Dodge || b.State == ActionState.Dodge) return;
            var left = before >= 0 ? a : b;
            var right = before >= 0 ? b : a;
            float min = -Edge, max = Edge;
            if (a.Y == Shelf)
            {
                min = a.X < 0 ? -5.3f : 2.1f;
                max = a.X < 0 ? -2.1f : 5.3f;
            }
            float center = (left.X + right.X) * .5f;
            left.X = Math.Max(min, Math.Min(max-gap, center-gap*.5f));
            right.X = Math.Min(max, left.X+gap);
            left.VX = Math.Min(left.VX,0);
            right.VX = Math.Max(right.VX,0);
        }

        private static float Approach(float value, float target, float amount) =>
            value < target ? Math.Min(target, value + amount) : Math.Max(target, value - amount);

        private static void FreeState(Fighter p)
        {
            ActionState next = !p.Grounded ? ActionState.Air :
                p.Held.Move == 0 ? ActionState.Idle : ActionState.Run;
            if (next != p.State) p.Frame = 0;
            p.State = next;
        }

        private static bool Locked(Fighter p, int i)
        {
            switch (p.State)
            {
                case ActionState.Stun: return p.Frame < p.StunFrames;
                case ActionState.Dodge: return p.Frame < (i == 0 ? 18 : 20);
                case ActionState.Light:
                case ActionState.Heavy: return p.Frame < AttackFor(i, p.State).Duration;
                case ActionState.Guard: return p.BlockLock > 0 && p.Grounded;
                default: return false;
            }
        }

        private void Advance(int i, float separation)
        {
            Fighter p = Players[i];
            if (p.State == ActionState.Out)
            {
                p.Frame++;
                if (--p.Respawn == 0) p.Spawn(i, false);
                return;
            }

            if (p.Invincible > 0) p.Invincible--;
            if (p.Grounded && !(p.Y == 0 && Math.Abs(p.X) <= Edge || p.Y == Shelf && OnShelf(p.X)))
                p.Grounded = false;

            if (!Locked(p, i))
                ChooseAction(i, p, separation);
            if (p.BlockLock > 0) p.BlockLock--;

            p.Frame++;
            Move(i, p);
            if (p.State == ActionState.Guard)
            {
                if (--p.Shield <= 0) BreakShield(i);
            }
            else if (p.State != ActionState.Stun && p.Shield < FullShield)
                p.Shield++;

            p.AgeBuffers();
        }

        private void ChooseAction(int i, Fighter p, float separation)
        {
            int dir = p.Held.Move;
            if (dir != 0) p.Face = dir;
            else if (Math.Abs(separation) > 0.05f) p.Face = Math.Sign(separation);

            if (p.DropBuffer > 0 && p.Grounded && p.Y == Shelf)
            {
                p.DropBuffer = p.Coyote = 0;
                p.Grounded = false;
                p.Y -= 0.01f;
                p.VY = -5;
            }

            if (p.JumpBuffer > 0 && (p.Grounded || p.Coyote > 0 || p.AirJump))
            {
                bool first = p.Grounded || p.Coyote > 0;
                if (!first) p.AirJump = false;
                p.VY = first ? (i == 0 ? 18.8f : 18f) : (i == 0 ? 17f : 16.5f);
                p.Grounded = false;
                p.Coyote = p.JumpBuffer = 0;
                p.Frame = 0;
                Events[i] |= Signal.Jump;
            }

            if (p.GuardBuffer > 0 && (p.Grounded ? dir != 0 : p.AirDodge))
            {
                p.AerialDash = !p.Grounded;
                if (p.AerialDash) p.AirDodge = false;
                p.State = ActionState.Dodge;
                p.Frame = p.GuardBuffer = p.AttackBuffer = p.Coyote = 0;
                p.Invincible = Math.Max(p.Invincible, 9);
                p.VX = dir * (i == 0 ? 19.2f : 17.4f);
                p.VY = p.Grounded ? 0 : dir == 0 ? 16.2f : 9.6f;
                Events[i] |= Signal.Dodge;
            }
            else if (p.AttackBuffer > 0)
            {
                p.State = p.HeavyQueued ? ActionState.Heavy : ActionState.Light;
                p.Frame = p.Invincible = p.AttackBuffer = p.GuardBuffer = 0;
                p.Connected = false;
            }
            else if (p.Grounded && (p.Held.Guard || p.GuardBuffer > 0))
            {
                if (p.State != ActionState.Guard) p.Frame = 0;
                p.State = ActionState.Guard;
                p.GuardBuffer = 0;
            }
            else FreeState(p);
        }

        private void Move(int i, Fighter p)
        {
            bool wasGrounded = p.Grounded;
            bool dashing = p.State == ActionState.Dodge && p.Frame <= 10;
            switch (p.State)
            {
                case ActionState.Dodge:
                    if (p.Frame == 11 && p.AerialDash) p.VY = Math.Min(p.VY, 3f);
                    if (!dashing) p.VX *= 0.68f;
                    break;
                case ActionState.Stun:
                    p.VX *= p.Grounded ? 0.86f : 0.978f;
                    break;
                case ActionState.Guard:
                    p.VX = Approach(p.VX, 0, 1.2f);
                    break;
                case ActionState.Light:
                case ActionState.Heavy:
                    Strike move = AttackFor(i, p.State);
                    if (p.Frame == move.Start) Events[i] |= Signal.Swing;
                    if (p.Grounded)
                    {
                        p.VX = Approach(p.VX, 0, 1.7f);
                        if (p.Frame == move.Start - 2) p.VX = p.Face * move.Lunge;
                    }
                    else p.VX = Approach(p.VX, p.Held.Move * 7f, 0.4f);
                    break;
                default:
                    float speed = i == 0 ? 10.8f : 9.3f;
                    float accel = p.Grounded ? 2.6f : p.Held.Move == 0 ? 0.32f : 1.05f;
                    p.VX = Approach(p.VX, p.Held.Move * speed, accel);
                    break;
            }

            p.X += p.VX / 60f;
            if (wasGrounded)
            {
                p.Grounded = p.Y == 0 ? Math.Abs(p.X) <= Edge : OnShelf(p.X);
                if (!p.Grounded) p.Coyote = 5;
            }
            else
            {
                if (p.Coyote > 0) p.Coyote--;
                if (!(dashing && p.AerialDash))
                {
                    bool fast = p.Held.Drop && p.VY <= 0 && p.State != ActionState.Stun;
                    p.VY = Math.Max(fast ? -28f : -21f, p.VY - (fast ? 2.4f : 0.8f));
                }
                float oldY = p.Y;
                p.Y += p.VY / 60f;
                if (oldY >= Shelf && p.Y <= Shelf && OnShelf(p.X)) Land(i, p, Shelf);
                else if (oldY >= 0 && p.Y <= 0 && Math.Abs(p.X) <= Edge) Land(i, p, 0);
            }

            if (p.State == ActionState.Idle || p.State == ActionState.Run ||
                p.State == ActionState.Air || p.State == ActionState.Guard && !p.Grounded)
                FreeState(p);
        }

        private void Land(int i, Fighter p, float y)
        {
            p.Y = y;
            p.VY = 0;
            p.Grounded = p.AirJump = p.AirDodge = true;
            p.Coyote = 0;
            Events[i] |= Signal.Land;
        }
    }
}
