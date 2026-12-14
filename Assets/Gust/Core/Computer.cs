using System;

namespace Gust
{
    public sealed partial class Match
    {
        // Decisions are value types. Polling either side never consumes random numbers.
        private Controls kitePlan, micaPlan;
        private int thinkingTick;

        public Controls Cpu(int index)
        {
            if ((uint)index > 1) throw new ArgumentOutOfRangeException(nameof(index));
            if (Winner != -1 || Players[index].State == ActionState.Out) return default;
            return index == 0 ? kitePlan : micaPlan;
        }

        private void PlanComputers()
        {
            if (thinkingTick % 7 == 0) kitePlan = Decide(0);
            if (thinkingTick % 8 == 0) micaPlan = Decide(1);
            thinkingTick++;
        }

        private int Roll(int i)
        {
            unchecked
            {
                uint x = 0x47555354u ^ ((uint)thinkingTick * 0x9E3779B9u) ^ ((uint)i * 0x85EBCA6Bu);
                x ^= x >> 16;
                x *= 0x7FEB352Du;
                x ^= x >> 15;
                return (int)(x % 100);
            }
        }

        private Controls Decide(int i)
        {
            Fighter p = Players[i], other = Players[1 - i];
            if (p.State == ActionState.Out) return default;
            int inward = -Math.Sign(p.X);
            int roll = Roll(i);
            float edgeDistance = Math.Abs(p.X);
            if (!p.Grounded && (edgeDistance > Edge - 0.35f || p.Y < 0))
            {
                // Preserve the second jump and dash until the initial rise has slowed.
                bool rise = p.VY < 2 && (p.Y < 0.9f || edgeDistance > Edge + 1.5f);
                bool jump = rise && (p.AirJump || p.Coyote > 0) && !p.Held.Jump;
                return new Controls
                {
                    Move = p.Y < 0 && edgeDistance < 5.5f ? 0 : inward,
                    Jump = jump,
                    Guard = rise && !jump && !p.AirJump && p.AirDodge
                };
            }

            if (other.State == ActionState.Out || other.Invincible > 0)
                return new Controls { Move = edgeDistance > 2 ? inward : 0 };

            float dx = other.X - p.X, dy = other.Y - p.Y;
            float distance = Math.Abs(dx);
            int toward = Math.Sign(dx);
            bool nearEdge = edgeDistance > Edge - 1.35f && toward != inward;
            if (p.Grounded && p.Y == Shelf && dy < -1.8f)
                return new Controls { Drop = true, Move = nearEdge ? 0 : toward };
            if (p.State == ActionState.Stun || p.State == ActionState.Dodge)
                return new Controls { Move = edgeDistance > 4 ? inward : 0 };

            bool threat = other.State == ActionState.Heavy || other.State == ActionState.Light;
            if (threat && p.Grounded && distance < 3.1f && Math.Abs(dy) < 2f &&
                other.Frame <= AttackFor(1 - i, other.State).End && roll < 49)
                return new Controls { Guard = true, Move = roll < 10 && !nearEdge ? toward : 0 };

            if (p.State == ActionState.Light || p.State == ActionState.Heavy)
                return new Controls { Move = !p.Grounded && distance > 1.3f && !nearEdge ? toward : 0 };

            bool heavy = roll < (other.State == ActionState.Guard ? 83 : other.Damage >= 55 ? 54 : 29);
            Strike move = AttackFor(i, heavy ? ActionState.Heavy : ActionState.Light);
            if (distance <= move.Reach + (heavy ? 0.32f : 0.08f) && dy <= move.Top && dy >= -1.55f)
            {
                if (roll > 89) return new Controls { Move = edgeDistance < 4 ? -toward : inward };
                return new Controls { Move = toward, Light = !heavy, Heavy = heavy };
            }

            bool leap = dy > 1.5f && distance < 5 ||
                        p.Grounded && distance > 3 && distance < 6 && roll < 9;
            return new Controls
            {
                Move = nearEdge || distance < 0.5f ? 0 : toward,
                Jump = leap && (p.Grounded || p.VY <= 0 && p.AirJump) && !p.Held.Jump,
                Drop = !p.Grounded && dy < -1.8f
            };
        }
    }
}
