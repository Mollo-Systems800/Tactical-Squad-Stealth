using BlackoutProtocol.Core;
using UnityEngine;

namespace BlackoutProtocol.Squad
{
    [DisallowMultipleComponent]
    public sealed class NoiseEmitter : MonoBehaviour
    {
        [SerializeField] private LayerMask floorMask = 1 << 8;
        private Vector3 previousPosition, lastOrigin;
        private float carriedDistance, lastRadius;
        private double visibleUntil;
        private OperatorStance previousStance;
        private bool tracking;

        internal void Sample(Vector3 position, OperatorStance stance, float roleMultiplier, float speed, float dt)
        {
            Vector3 from = previousPosition;
            previousPosition = position;
            if (!tracking || previousStance != stance)
            {
                carriedDistance = 0f;
                previousStance = stance;
                tracking = true;
                return;
            }

            float distance = Vector3.Distance(from, position);
            // Warps and large corrections are not footsteps.
            if (distance > Mathf.Max(0.6f, speed * dt * 2f + 0.15f))
            { carriedDistance = 0f; return; }
            if (speed < Operator.MovementThreshold || distance <= 0.0001f) return;

            float stride = stance == OperatorStance.Crouch ? 0.84f : stance == OperatorStance.Run ? 1.56f : 1.1f;
            float baseRadius = stance == OperatorStance.Crouch ? 2f : stance == OperatorStance.Run ? 14f : 6f;
            float nextStep = stride - carriedDistance;
            while (nextStep <= distance)
            {
                Vector3 origin = Vector3.LerpUnclamped(from, position, nextStep / distance);
                float surfaceMultiplier = 1f;
                StepSoundSurface soundSurface = StepSoundSurface.Concrete;
                if (Physics.Raycast(origin + Vector3.up * 0.35f, Vector3.down, out RaycastHit hit, 0.8f,
                    floorMask, QueryTriggerInteraction.Ignore))
                {
                    origin = hit.point;
                    // Support a tag on the collider or an enclosing piece of level geometry.
                    NoiseSurface surface = hit.collider.GetComponentInParent<NoiseSurface>();
                    if (surface != null && surface.isActiveAndEnabled)
                    {
                        surfaceMultiplier = surface.Multiplier;
                        soundSurface = surface.Surface switch
                        {
                            FootstepSurface.Grass => StepSoundSurface.Grass,
                            FootstepSurface.MetalOrGravel => StepSoundSurface.Metal,
                            _ => StepSoundSurface.Concrete
                        };
                    }
                }
                lastOrigin = origin;
                lastRadius = baseRadius * roleMultiplier * surfaceMultiplier;
                visibleUntil = Time.timeAsDouble + 0.75;
                if (lastRadius > 0f)
                {
                    EventBus.Publish(new NoiseEvent(origin, lastRadius, NoiseType.Step, gameObject));
                    EventBus.Publish(new StepSoundEvent(origin, soundSurface, stance));
                }
                nextStep += stride;
            }
            carriedDistance = stride - (nextStep - distance);
        }

        internal void ResetTravel() { tracking = false; carriedDistance = 0f; }
        private void OnDisable() { ResetTravel(); lastRadius = 0f; }

        private void OnDrawGizmos()
        {
            if (!Application.isPlaying || lastRadius <= 0f || Time.timeAsDouble > visibleUntil) return;
            Gizmos.color = new Color(1f, 0.6f, 0.15f);
            Gizmos.DrawWireSphere(lastOrigin, lastRadius);
        }
    }
}
