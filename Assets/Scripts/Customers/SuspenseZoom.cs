using System;
using System.Collections;
using UnityEngine;

namespace Tindahan.Customers
{
    /// <summary>
    /// The suspense moment after a decision: the camera closes in on the customer's face, holds for a
    /// beat, and eases back. What happens next (walking away, or a jumpscare) is the answer.
    /// </summary>
    public static class SuspenseZoom
    {
        private const float ZoomInSeconds = 1.0f;
        private const float HoldSeconds = 0.3f;
        private const float ZoomOutSeconds = 0.25f;
        private const float ZoomedFov = 0.55f;   // part of the normal field of view; smaller = closer

        public static IEnumerator Play(Customer customer, Action finished)
        {
            Camera cam = Camera.main;
            if (cam != null && customer != null)
            {
                float startFov = cam.fieldOfView;
                Quaternion startRotation = cam.transform.rotation;
                Quaternion faceRotation = Quaternion.LookRotation(FacePoint(customer) - cam.transform.position);

                // Close in. (Scaled time, so pausing the game pauses this too.)
                for (float t = 0f; t < ZoomInSeconds; t += Time.deltaTime)
                {
                    float k = Mathf.SmoothStep(0f, 1f, t / ZoomInSeconds);
                    cam.fieldOfView = Mathf.Lerp(startFov, startFov * ZoomedFov, k);
                    cam.transform.rotation = Quaternion.Slerp(startRotation, faceRotation, Mathf.Clamp01(k * 2f));
                    yield return null;
                }

                yield return new WaitForSeconds(HoldSeconds);

                for (float t = 0f; t < ZoomOutSeconds; t += Time.deltaTime)
                {
                    float k = t / ZoomOutSeconds;
                    cam.fieldOfView = Mathf.Lerp(startFov * ZoomedFov, startFov, k);
                    cam.transform.rotation = Quaternion.Slerp(faceRotation, startRotation, k);
                    yield return null;
                }
                cam.fieldOfView = startFov;
                cam.transform.rotation = startRotation;
            }
            finished();
        }

        // Roughly the face: a little below the top of the model.
        private static Vector3 FacePoint(Customer customer)
        {
            Renderer[] renderers = customer.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return customer.transform.position + Vector3.up * 1.5f;
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers) b.Encapsulate(r.bounds);
            return new Vector3(b.center.x, b.max.y - 0.18f, b.center.z);
        }
    }
}
