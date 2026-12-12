using UnityEngine;

namespace PirateGame.UI
{
    public sealed class CampaignRouteMotion
    {
        private readonly CampaignSeaRoute route;
        private int inputDirection;

        public float Distance { get; private set; }
        public float Speed { get; private set; }
        public float Angle { get; private set; }
        public Vector2 Position { get; private set; }
        public Vector2 Tangent { get; private set; }

        public CampaignRouteMotion(CampaignSeaRoute route, float distance, float angle)
        {
            this.route = route;
            Distance = Mathf.Clamp(distance, 0f, route.Length);
            Angle = angle;
            SampleRoute();
        }

        public void Step(Vector2 input, float deltaTime, float maxSpeed, float accelerationTime,
            float decelerationTime, float rotationSpeed)
        {
            if (deltaTime <= 0f) return;

            // Route geometry is Y-down. Keyboard and RectTransform directions are Y-up.
            float alignment = Vector2.Dot(input.normalized, new Vector2(Tangent.x, -Tangent.y));
            int direction = alignment < 0f ? -1 : 1;
            float threshold = inputDirection == direction ? .18f : .28f;
            inputDirection = Mathf.Abs(alignment) >= threshold ? direction : 0;
            float target = inputDirection * maxSpeed;
            if (Distance <= 0f && target < 0f || Distance >= route.Length && target > 0f) target = 0f;

            float remaining = deltaTime;
            float deceleration = maxSpeed / decelerationTime;
            float displacement = 0f;
            if (Speed * target < 0f)
            {
                // Finish braking before accelerating in the opposite direction.
                float brakingTime = Mathf.Min(Mathf.Abs(Speed) / deceleration, remaining);
                displacement += AdvanceSpeed(0f, deceleration, brakingTime);
                remaining -= brakingTime;
            }
            float rate = target == 0f ? deceleration : maxSpeed / accelerationTime;
            displacement += AdvanceSpeed(target, rate, remaining);

            float next = Mathf.Clamp(Distance + displacement, 0f, route.Length);
            int travel = next > Distance ? 1 : next < Distance ? -1 : 0;
            Distance = next;
            if (Distance <= 0f && Speed < 0f || Distance >= route.Length && Speed > 0f) Speed = 0f;
            if (travel == 0) return;

            SampleRoute();
            Face(travel, rotationSpeed * deltaTime);
        }

        public void MoveToEntryDistance(float distance, float rotationStep)
        {
            int travel = distance > Distance ? 1 : distance < Distance ? -1 : 0;
            Distance = Mathf.Clamp(distance, 0f, route.Length);
            Speed = 0f;
            inputDirection = 0;
            SampleRoute();
            if (travel != 0) Face(travel, rotationStep);
        }

        private void Face(int travel, float rotationStep)
        {
            float facing = Mathf.Atan2(-Tangent.y * travel, Tangent.x * travel) * Mathf.Rad2Deg;
            Angle = Mathf.MoveTowardsAngle(Angle, facing, rotationStep);
        }

        private float AdvanceSpeed(float target, float rate, float time)
        {
            // Integrate the ramp and any time spent at its target separately.
            float rampTime = Mathf.Abs(target - Speed) / rate;
            float stepTime = Mathf.Min(time, rampTime);
            float next = time >= rampTime ? target : Mathf.MoveTowards(Speed, target, rate * stepTime);
            float distance = (Speed + next) * .5f * stepTime + target * (time - stepTime);
            Speed = next;
            return distance;
        }

        private void SampleRoute()
        {
            route.Evaluate(Distance, out var position, out var tangent);
            Position = position;
            Tangent = tangent;
        }
    }
}
