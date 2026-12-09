using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace authoring
{
    /// <summary>
    /// Grey-box of one vitrine (display case), built from measurements typed in the Inspector.
    /// In the editor it is grey, so art can be placed against the case's real walls. On the headset it is a set of
    /// invisible occluders: the real case frame and the real objects then hide virtual content that sits behind them.
    ///
    /// Put it on an empty directly under the artwork's StationContent, so it is shown whenever the station is aligned.
    /// Build from the component's ⋮ menu: "Build grey-box". Rebuild after changing measurements.
    /// </summary>
    
    public class VitrineModel : MonoBehaviour
    {
        [Serializable]
        public class CaseObject
        {
            public string name = "Vinaigrette";

            [Tooltip("Centre of the object's base, in metres: x across (0 = middle), y above the case floor, z behind the glass.")]
            public Vector3 basePosition = new(0f, 0f, 0.15f);

            [Tooltip("Widest diameter, in metres.")]
            public float diameter = 0.04f;

            [Tooltip("Height, in metres.")]
            public float height = 0.07f;
        }

        [Header("Inside of the case (m)")]
        [Tooltip("Inside width = width of the opening.")]
        [SerializeField] float width = 0.6f;

        [Tooltip("Inside height = height of the opening, from the case floor.")]
        [SerializeField] float height = 0.45f;

        [Tooltip("From the glass to the back wall.")]
        [SerializeField] float depth = 0.35f;

        [Tooltip("Thickness of the generated back, side, floor and top walls. They sit just outside the inside volume.")]
        [SerializeField] float wallThickness = 0.01f;

        [Header("Frame around the opening (m)")]
        [Tooltip("How far the visible frame reaches out from the edge of the opening.")]
        [SerializeField] float frameWidth = 0.05f;

        [Tooltip("Front-to-back thickness of the frame, in front of the glass.")]
        [SerializeField] float frameThickness = 0.02f;

        [Header("Real objects in the case")]
        [SerializeField] List<CaseObject> objects = new() { new CaseObject() };

        [Header("Occlusion")]
        [Tooltip("Grows the frame and object occluders so small alignment errors don't let virtual content peek over a real edge (m).")]
        [SerializeField] float occluderMargin = 0.004f;

        [Tooltip("Invisible material that hides virtual content behind it. Created on Build if empty " +
                 "(shader MuseumGuide/VitrineOccluder, Render Queue 2000).")]
        [SerializeField] Material occluderMaterial;

        [Tooltip("Material for the grey look while authoring. Empty = the default material, filled in on Build.")]
        [SerializeField] Material greyMaterial;

        [Tooltip("Show the parts as occluders (invisible) instead of grey in the editor. Builds on the headset always use occluders.")]
        [SerializeField] bool showAsOccluders;

        const string PartsName = "Generated";

        void Awake()
        {
            // Never let the grey look reach the headset: a grey box would cover the real case.
            if (!Application.isEditor) ApplyMaterial(true);
        }

        [ContextMenu("Build grey-box")]
        void Build()
        {
#if UNITY_EDITOR
            if (Application.isPlaying)
            {
                Debug.LogWarning("[Authoring] Build the vitrine grey-box in Edit mode, not Play mode.", this);
                return;
            }

            UnityEditor.Undo.RecordObject(this, "Build vitrine grey-box");
            var old = transform.Find(PartsName);
            if (old != null) UnityEditor.Undo.DestroyObjectImmediate(old.gameObject);

            var parts = new GameObject(PartsName).transform;
            parts.SetParent(transform, false);

            float w = width, h = height, d = depth, t = wallThickness;
            float fw = frameWidth, ft = frameThickness, m = occluderMargin;

            // Case shell, just outside the inside volume, so art can sit against its inner faces.
            AddBox(parts, "Back", new Vector3(0f, h / 2f, d + t / 2f), new Vector3(w + 2f * t, h + 2f * t, t));
            AddBox(parts, "Left", new Vector3(-(w + t) / 2f, h / 2f, d / 2f), new Vector3(t, h + 2f * t, d));
            AddBox(parts, "Right", new Vector3((w + t) / 2f, h / 2f, d / 2f), new Vector3(t, h + 2f * t, d));
            AddBox(parts, "Floor", new Vector3(0f, -t / 2f, d / 2f), new Vector3(w, t, d));
            AddBox(parts, "Top", new Vector3(0f, h + t / 2f, d / 2f), new Vector3(w, t, d));

            // Frame around the opening, in front of the glass. Each strip reaches the margin into the opening.
            float z = -ft / 2f, outerWidth = w + 2f * fw, strip = fw + m;
            AddBox(parts, "FrameTop", new Vector3(0f, h + (fw - m) / 2f, z), new Vector3(outerWidth, strip, ft));
            AddBox(parts, "FrameBottom", new Vector3(0f, (m - fw) / 2f, z), new Vector3(outerWidth, strip, ft));
            AddBox(parts, "FrameLeft", new Vector3(-w / 2f + (m - fw) / 2f, h / 2f, z), new Vector3(strip, h - 2f * m, ft));
            AddBox(parts, "FrameRight", new Vector3(w / 2f - (m - fw) / 2f, h / 2f, z), new Vector3(strip, h - 2f * m, ft));

            // Real objects as cylinders, grown by the margin. Unity's cylinder is 1 unit wide and 2 units tall.
            foreach (var o in objects)
            {
                if (o == null) continue;
                float diameter = o.diameter + 2f * m, objectHeight = o.height + m;
                AddPrimitive(parts, PrimitiveType.Cylinder, o.name,
                    o.basePosition + new Vector3(0f, objectHeight / 2f, 0f),
                    new Vector3(diameter, objectHeight / 2f, diameter));
            }

            UnityEditor.Undo.RegisterCreatedObjectUndo(parts.gameObject, "Build vitrine grey-box");
            EnsureOccluderMaterial();
            ApplyMaterial(showAsOccluders);
#endif
        }

        [ContextMenu("Show as grey")]
        void ShowAsGrey() => SetShowAsOccluders(false);

        [ContextMenu("Show as occluders")]
        void ShowAsOccluders() => SetShowAsOccluders(true);

        void SetShowAsOccluders(bool occlude)
        {
#if UNITY_EDITOR
            UnityEditor.Undo.RecordObject(this, "Vitrine look");
#endif
            showAsOccluders = occlude;
            ApplyMaterial(occlude);
        }

        void ApplyMaterial(bool occlude)
        {
#if UNITY_EDITOR
            if (occlude) EnsureOccluderMaterial();
#endif
            var material = occlude ? occluderMaterial : greyMaterial;
            if (material == null)
            {
                if (occlude) Debug.LogError("[Authoring] VitrineModel has no occluder material; rebuild it in the editor.", this);
                return;
            }

            var parts = transform.Find(PartsName);
            if (parts == null) return;
            foreach (var r in parts.GetComponentsInChildren<Renderer>(true))
            {
#if UNITY_EDITOR
                if (!Application.isPlaying) UnityEditor.Undo.RecordObject(r, "Vitrine look");
#endif
                r.sharedMaterial = material;
            }
        }

        void OnDrawGizmosSelected()
        {
            // Outline of the inside volume, so it can be lined up before building.
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.9f);
            Gizmos.DrawWireCube(new Vector3(0f, height / 2f, depth / 2f), new Vector3(width, height, depth));
            Gizmos.matrix = Matrix4x4.identity;
        }

#if UNITY_EDITOR
        const string OccluderShaderName = "MuseumGuide/VitrineOccluder";
        const string OccluderMaterialPath = "Assets/Materials/VitrineOccluder.mat";

        void EnsureOccluderMaterial()
        {
            if (occluderMaterial != null)
            {
                // Repoint older materials (MRUK's InvisibleOccluder rendered pink on the headset).
                var current = Shader.Find(OccluderShaderName);
                if (current != null && occluderMaterial.shader != current)
                {
                    occluderMaterial.shader = current;
                    occluderMaterial.renderQueue = 2000;
                    UnityEditor.EditorUtility.SetDirty(occluderMaterial);
                }
                return;
            }

            occluderMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(OccluderMaterialPath);
            if (occluderMaterial == null)
            {
                var shader = Shader.Find(OccluderShaderName);
                if (shader == null)
                {
                    Debug.LogError($"[Authoring] Shader '{OccluderShaderName}' not found (Assets/Shaders/VitrineOccluder.shader).", this);
                    return;
                }
                if (!UnityEditor.AssetDatabase.IsValidFolder("Assets/Materials"))
                    UnityEditor.AssetDatabase.CreateFolder("Assets", "Materials");

                // Queue 2000 draws the occluders before any sprite or particle, so they can hide what is behind them.
                occluderMaterial = new Material(shader) { renderQueue = 2000 };
                UnityEditor.AssetDatabase.CreateAsset(occluderMaterial, OccluderMaterialPath);
            }
            UnityEditor.EditorUtility.SetDirty(this);
        }

        void AddBox(Transform parent, string partName, Vector3 position, Vector3 size) =>
            AddPrimitive(parent, PrimitiveType.Cube, partName, position, size);

        void AddPrimitive(Transform parent, PrimitiveType type, string partName, Vector3 position, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = partName;
            DestroyImmediate(go.GetComponent<Collider>()); // must never block the gaze ray
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;

            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            if (greyMaterial == null) greyMaterial = r.sharedMaterial;
        }
#endif
    }
}
