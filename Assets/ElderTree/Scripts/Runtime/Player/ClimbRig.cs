using UnityEngine;

namespace ElderTree.Player
{
    /// <summary>
    /// Hands and feet on a vine wall (PlayerController.Climb). The body holds a frozen pose from the pack; this reaches
    /// the limbs onto the face with humanoid IK, crossing (left hand with right foot) as the climber moves, and at the
    /// top plants both hands on the lip while the body pulls over. Added at runtime to whichever model is animating.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public class ClimbRig : MonoBehaviour
    {
        public PlayerController player;
        public float handHeight = 1.82f;
        public float handSpread = 0.27f;
        public float footHeight = 0.32f;
        public float footSpread = 0.17f;
        public float reach = 0.22f;

        Animator animator;
        float weight;
        Vector3 lipL, lipR;
        bool lipSet;

        void Awake() => animator = GetComponent<Animator>();

        void Update()
        {
            if (player == null) return;
            float want = player.ClimbIKActive ? 1f : 0f;
            weight = Mathf.MoveTowards(weight, want, Time.deltaTime * (want > weight ? 7f : 5f));
        }

        void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0 || player == null || animator == null) return;
            var c = player.ClimbFace;
            if (weight <= 0.001f || c == null)
            {
                lipSet = false;
                if (!player.ClimbIKActive && weight <= 0.001f) return;
                Clear();
                return;
            }
            Vector3 feet = player.transform.position;
            Vector3 l = c.Local(feet);
            float s = Mathf.Sin(player.ClimbPhase * Mathf.PI * 2f);
            float e = Mathf.Lerp(0.45f, 1f, player.ClimbEffort);
            float m = player.MantleProgress;

            // the climber faces into the wall: their left is the face's +Right
            Vector3 handL = c.World(l.x + handSpread, l.y + handHeight + reach * s * e, 0.06f);
            Vector3 handR = c.World(l.x - handSpread, l.y + handHeight - reach * s * e, 0.06f);
            Vector3 footL = c.World(l.x + footSpread, l.y + footHeight - reach * 0.8f * s * e, 0.1f);
            Vector3 footR = c.World(l.x - footSpread, l.y + footHeight + reach * 0.8f * s * e, 0.1f);

            if (m > 0f)
            {
                // pulling over: both hands slap onto the lip and stay there while the body goes past them
                if (!lipSet)
                {
                    lipL = c.World(l.x + handSpread, c.height + 0.02f, -0.18f);
                    lipR = c.World(l.x - handSpread, c.height + 0.02f, -0.18f);
                    lipSet = true;
                }
                float k = Mathf.Clamp01(m / 0.25f);
                handL = Vector3.Lerp(handL, lipL, k);
                handR = Vector3.Lerp(handR, lipR, k);
            }
            float hw = weight * (m > 0.6f ? 1f - (m - 0.6f) / 0.4f : 1f);
            float fw = weight * (m > 0f ? Mathf.Clamp01(1f - m * 2.5f) : 1f);

            Set(AvatarIKGoal.LeftHand, handL, hw);
            Set(AvatarIKGoal.RightHand, handR, hw);
            Set(AvatarIKGoal.LeftFoot, footL, fw);
            Set(AvatarIKGoal.RightFoot, footR, fw);
            // elbows out and down, knees out toward the wall
            Vector3 n = c.Normal, side = c.Right;
            Hint(AvatarIKHint.LeftElbow, c.World(l.x + 0.55f, l.y + 1.25f, 0.55f), hw);
            Hint(AvatarIKHint.RightElbow, c.World(l.x - 0.55f, l.y + 1.25f, 0.55f), hw);
            Hint(AvatarIKHint.LeftKnee, c.World(l.x + 0.4f, l.y + 0.7f, 0.05f), fw);
            Hint(AvatarIKHint.RightKnee, c.World(l.x - 0.4f, l.y + 0.7f, 0.05f), fw);
            // hands flat on the face, fingers up
            Quaternion palm = Quaternion.LookRotation(Vector3.up, n);
            animator.SetIKRotation(AvatarIKGoal.LeftHand, palm);
            animator.SetIKRotation(AvatarIKGoal.RightHand, palm);
            animator.SetIKRotationWeight(AvatarIKGoal.LeftHand, hw * 0.6f);
            animator.SetIKRotationWeight(AvatarIKGoal.RightHand, hw * 0.6f);
            // toes into the wall
            Quaternion toe = Quaternion.LookRotation(-n, Vector3.up);
            animator.SetIKRotation(AvatarIKGoal.LeftFoot, toe);
            animator.SetIKRotation(AvatarIKGoal.RightFoot, toe);
            animator.SetIKRotationWeight(AvatarIKGoal.LeftFoot, fw * 0.7f);
            animator.SetIKRotationWeight(AvatarIKGoal.RightFoot, fw * 0.7f);
            // look up the wall
            animator.SetLookAtPosition(c.World(l.x, l.y + 2.6f, 0f) + side * 0f);
            animator.SetLookAtWeight(weight * 0.6f, 0.1f, 0.6f, 0f, 0.6f);
        }

        void Set(AvatarIKGoal g, Vector3 p, float w)
        {
            animator.SetIKPosition(g, p);
            animator.SetIKPositionWeight(g, w);
        }

        void Hint(AvatarIKHint h, Vector3 p, float w)
        {
            animator.SetIKHintPosition(h, p);
            animator.SetIKHintPositionWeight(h, w);
        }

        void Clear()
        {
            foreach (AvatarIKGoal g in new[] { AvatarIKGoal.LeftHand, AvatarIKGoal.RightHand, AvatarIKGoal.LeftFoot, AvatarIKGoal.RightFoot })
            {
                animator.SetIKPositionWeight(g, 0f);
                animator.SetIKRotationWeight(g, 0f);
            }
        }

        public static void Ensure(Animator a, PlayerController p)
        {
            if (a == null) return;
            var r = a.GetComponent<ClimbRig>();
            if (r == null) r = a.gameObject.AddComponent<ClimbRig>();
            r.player = p;
        }
    }
}
