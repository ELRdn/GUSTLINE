using System;

namespace Gust
{
    public sealed partial class Match
    {
        private readonly struct Strike
        {
            internal readonly int Start, End, Duration, Damage, Pressure, Stun;
            internal readonly float Reach, Top, Lunge, Horizontal, Vertical, Growth;

            internal Strike(int start, int end, int duration, int damage, int pressure,
                int stun, float reach, float top, float lunge, float horizontal, float vertical, float growth)
            {
                Start = start;
                End = end;
                Duration = duration;
                Damage = damage;
                Pressure = pressure;
                Stun = stun;
                Reach = reach;
                Top = top;
                Lunge = lunge;
                Horizontal = horizontal;
                Vertical = vertical;
                Growth = growth;
            }
        }

        private static readonly Strike KiteLight = new Strike(4, 6, 16, 6, 32, 13,
            1.85f, 1.55f, 4, 6.2f, 5.4f, 0.078f);
        private static readonly Strike KiteHeavy = new Strike(12, 15, 36, 14, 108, 21,
            2.25f, 1.65f, 12, 12f, 8.4f, 0.22f);
        private static readonly Strike MicaLight = new Strike(5, 8, 19, 8, 40, 15,
            2.05f, 1.95f, 3, 6.8f, 6.5f, 0.085f);
        private static readonly Strike MicaHeavy = new Strike(15, 19, 42, 17, 126, 25,
            2.35f, Shelf + .15f, 5, 10.8f, 12f, 0.20f);

        private static Strike AttackFor(int i, ActionState state) => i == 0
            ? (state == ActionState.Light ? KiteLight : KiteHeavy)
            : (state == ActionState.Light ? MicaLight : MicaHeavy);

        private readonly struct Contact
        {
            internal readonly Strike Move;
            internal readonly bool Heavy, Blocked;
            internal readonly int Direction;

            internal Contact(Strike move, bool heavy, bool blocked, int direction)
            {
                Move = move;
                Heavy = heavy;
                Blocked = blocked;
                Direction = direction;
            }
        }

        private Contact CheckContact(int i)
        {
            Fighter p = Players[i], target = Players[1 - i];
            if ((p.State != ActionState.Light && p.State != ActionState.Heavy) ||
                p.Connected || target.Invincible > 0 || target.State == ActionState.Out) return default;
            Strike move = AttackFor(i, p.State);
            float dx = (target.X - p.X) * p.Face, dy = target.Y - p.Y;
            // Reach includes the target's radius. Both Y coordinates refer to the feet.
            if (p.Frame < move.Start || p.Frame > move.End ||
                dx < -0.38f || dx > move.Reach || dy < -1.65f || dy > move.Top) return default;
            return new Contact(move, p.State == ActionState.Heavy, target.State == ActionState.Guard, p.Face);
        }

        private void Resolve(int i, Contact hit)
        {
            if (hit.Direction == 0) return;
            Fighter p = Players[i], target = Players[1 - i];
            p.Connected = true;
            Strike move = hit.Move;
            if (hit.Blocked)
            {
                Events[1 - i] |= Signal.Block;
                HitStop = Math.Max(HitStop, 3);
                target.Shield -= move.Pressure;
                target.BlockLock = hit.Heavy ? 13 : 8;
                target.VX = hit.Direction * (hit.Heavy ? 8f : 5f);
                p.VX = -hit.Direction * 5f;
                if (target.Shield <= 0) BreakShield(1 - i);
                return;
            }

            target.Damage += move.Damage;
            float scale = i == 0 ? 0.9f : 1f; // MICA is the heavier recipient.
            float power = move.Growth * target.Damage;
            target.VX = hit.Direction * (move.Horizontal + power) * scale;
            target.VY = (move.Vertical + power * (i == 1 && hit.Heavy ? 0.9f : 0.52f)) * scale;
            target.StunFrames = move.Stun + (int)Math.Min(26f, power * 0.85f);
            target.State = ActionState.Stun;
            target.Frame = target.Coyote = target.BlockLock = 0;
            target.Grounded = false;
            Events[1 - i] |= Signal.Hit;
            HitStop = Math.Max(HitStop, hit.Heavy ? 7 : 4);
        }

        private void BreakShield(int i)
        {
            Fighter p = Players[i];
            p.State = ActionState.Stun;
            p.Frame = p.BlockLock = 0;
            p.StunFrames = 54;
            p.Shield = FullShield;
            p.Damage += 6;
            p.ClearBuffers();
            Events[i] |= Signal.Hit;
        }
    }
}
