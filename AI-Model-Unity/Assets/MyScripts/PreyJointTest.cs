using UnityEngine;

namespace Unity.MLAgentsExamples
{
    public class PreyJointTest : MonoBehaviour
    {
        public Transform body;
        public Transform[] legs;

        [Range(-1f, 1f)]
        public float xRotation;

        [Range(-1f, 1f)]
        public float yRotation;

        [Range(-1f, 1f)]
        public float strength = 0f;

        private JointDriveController jointController;

        void Start()
        {
            jointController = GetComponent<JointDriveController>();

            jointController.SetupBodyPart(body);

            foreach (Transform leg in legs)
            {
                jointController.SetupBodyPart(leg);
            }
        }

        void FixedUpdate()
        {
            foreach (Transform leg in legs)
            {
                var bodyPart = jointController.bodyPartsDict[leg];

                bodyPart.SetJointTargetRotation(
                    xRotation, yRotation, 0f
                );

                bodyPart.SetJointStrength(strength);
            }
        }
    }
}