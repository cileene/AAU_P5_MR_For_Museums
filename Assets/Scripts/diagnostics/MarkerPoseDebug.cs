using System.Collections.Generic;
using qr;
using UnityEngine;

namespace diagnostics
{
    /// <summary>
    /// Debug aid: draws a thin box exactly on every detected QR code (on the live tracked pose) and logs its
    /// distance from the head, to check whether the headset's estimate of the code matches the real code.
    /// The box's thin side is the marker's local Z; if the box stands edge-on to the code, the normal axis is different.
    /// Put it on any GameObject in the main scene; disable or remove it for the museum build.
    /// </summary>
    public class MarkerPoseDebug : MonoBehaviour
    {
        [Tooltip("Size of the drawn box: printed code width/height (x, y) and thickness (z), in metres.")]
        [SerializeField] Vector3 boxSize = new(0.07f, 0.07f, 0.005f);

        [Tooltip("Material for the box. Assign one (e.g. any bright URP Unlit material): shaders found by name at runtime may be stripped from the build.")]
        [SerializeField] Material material;

        [Tooltip("Only used when no material is assigned.")]
        [SerializeField] Color color = new(1f, 0.2f, 0.8f, 1f);

        [Tooltip("Head to measure distance from. Leave empty to use the main camera.")]
        [SerializeField] Transform head;

        readonly HashSet<Transform> marked = new();

        void OnEnable()
        {
            core.EventSystem.QrCodeScanned += OnQrCodeScanned;
            core.EventSystem.UnknownQrCodeScanned += OnUnknownQrCodeScanned;
        }

        void OnDisable()
        {
            core.EventSystem.QrCodeScanned -= OnQrCodeScanned;
            core.EventSystem.UnknownQrCodeScanned -= OnUnknownQrCodeScanned;
        }

        void OnQrCodeScanned(QrPayload payload, Transform marker) => Mark(payload.ToString(), marker);
        void OnUnknownQrCodeScanned(string raw, Transform marker) => Mark(raw, marker);

        void Mark(string label, Transform marker)
        {
            if (!marker) return;

            if (head == null && Camera.main != null) head = Camera.main.transform;
            if (head != null)
            {
                var toMarker = marker.position - head.position;
                var normal = marker.forward;
                var viewAngle = Vector3.Angle(-toMarker, normal);
                Debug.Log($"[MarkerDebug] '{label}' at {toMarker.magnitude:F3} m from head, " +
                          $"view angle to marker Z {viewAngle:F0}° (0 or 180 = Z is the code's normal)");
            }

            marked.RemoveWhere(t => !t);
            if (!marked.Add(marker)) return;

            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "MarkerPoseDebug";
            Destroy(box.GetComponent<Collider>()); // keep it out of the selection raycasts
            box.transform.SetParent(marker, false);
            box.transform.localScale = boxSize;

            if (material == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit");
                material = new Material(shader != null ? shader : Shader.Find("Unlit/Color")) { color = color };
                material.SetColor("_BaseColor", color);
            }
            box.GetComponent<Renderer>().sharedMaterial = material;
        }
    }
}
