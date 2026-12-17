using UnityEngine;

namespace MagicalCube
{
    [ExecuteAlways]
    [DefaultExecutionOrder(-200)]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class JellyCube : MonoBehaviour
    {
        /// <summary>Height of the undeformed cube (Blender's default cube is 2 m).</summary>
        public const float CubeHeight = 2f;

        [Header("Deformation (animated by Timeline)")]
        [Tooltip("Vertical scale offset with volume preservation. Negative = squash, positive = stretch.")]
        public float squash;
        [Tooltip("Sideways travel of the top along local X in metres. The body bends like a jelly beam.")]
        public float leanX;
        [Tooltip("Sideways travel of the top along local Z in metres. The body bends like a jelly beam.")]
        public float leanZ;
        [Tooltip("Bulges the middle of the cube outwards (landing impacts).")]
        public float bulge;
        [Tooltip("Twist of the top relative to the bottom in degrees.")]
        public float twist;

        [Header("Glow (animated by Timeline)")]
        [Range(0f, 1f)] public float glow;
        [Range(0f, 1f)] public float outlineTint;

        [Header("Look")]
        [Min(1)] public int subdivisions = 10;
        [ColorUsage(false, true)] public Color glowColor = new Color(1f, 0.45f, 0.85f);
        public float glowIntensity = 1.4f;
        public Color outlineColor = new Color(1f, 0.667f, 0.251f);
        public Color outlineMagicColor = new Color(1f, 0.35f, 0.8f);
        public float outlineScale = 1.035f;

        [Header("References")]
        public Transform outline;
        public Anchor[] anchors = new Anchor[0];

        /// <summary>A transform glued to a point of the cube surface.</summary>
        [System.Serializable]
        public class Anchor
        {
            public Transform target;
            public Vector3 restPosition;
            public Vector3 restNormal = Vector3.up;
            public Vector3 restTangent = Vector3.forward;
        }

        static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        static readonly int OutlineColorId = Shader.PropertyToID("_Color");

        Mesh mesh;
        Vector3[] restVertices;
        Vector3[] deformedVertices;
        MaterialPropertyBlock block;

        void OnEnable()
        {
            BuildMesh();
            Rebuild();
        }

        void OnDisable()
        {
            if (mesh == null)
            {
                return;
            }
            if (Application.isPlaying)
            {
                Destroy(mesh);
            }
            else
            {
                DestroyImmediate(mesh);
            }
            mesh = null;
        }

        void LateUpdate()
        {
            Rebuild();
        }

        // Called by the animation system when Timeline previews in edit mode.
        void OnDidApplyAnimationProperties()
        {
            Rebuild();
        }

        void OnValidate()
        {
            subdivisions = Mathf.Clamp(subdivisions, 1, 32);
        }

        /// <summary>Deforms a point given in Body space.</summary>
        public Vector3 Deform(Vector3 p)
        {
            float h = p.y / CubeHeight;
            float sy = Mathf.Max(0.05f, 1f + squash);
            float sxz = 1f / Mathf.Sqrt(sy);
            float hb = Mathf.Clamp01(h);
            float k = sxz * (1f + bulge * Mathf.Sin(Mathf.PI * hb));
            float x1 = p.x * k;
            float z1 = p.z * k;
            float angle = twist * Mathf.Deg2Rad * h;
            float c = Mathf.Cos(angle);
            float s = Mathf.Sin(angle);
            float x2 = x1 * c + z1 * s;
            float z2 = -x1 * s + z1 * c;
            float y2 = p.y * sy;

            float lean = Mathf.Sqrt(leanX * leanX + leanZ * leanZ);
            if (lean < 1e-5f)
            {
                return new Vector3(x2, y2, z2);
            }

            // Circular bend in the direction of the lean vector (cross-sections rotate with it).
            float dx = leanX / lean;
            float dz = leanZ / lean;
            float a = x2 * dx + z2 * dz;
            float b = -x2 * dz + z2 * dx;
            float phi = lean * 2f / CubeHeight;
            float radius = CubeHeight * sy / phi;
            float theta = phi * h;
            float a2 = radius - (radius - a) * Mathf.Cos(theta);
            float y3 = (radius - a) * Mathf.Sin(theta);
            return new Vector3(a2 * dx - b * dz, y3, a2 * dz + b * dx);
        }

        void BuildMesh()
        {
            if (mesh == null)
            {
                mesh = new Mesh { name = "JellyCube (runtime)", hideFlags = HideFlags.DontSave };
                mesh.MarkDynamic();
            }

            int n = Mathf.Max(1, subdivisions);
            Vector3[] normals = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            Vector3[] axisU = { Vector3.back, Vector3.forward, Vector3.right, Vector3.right, Vector3.right, Vector3.left };
            Vector3[] axisV = { Vector3.up, Vector3.up, Vector3.back, Vector3.forward, Vector3.up, Vector3.up };

            int perFace = (n + 1) * (n + 1);
            restVertices = new Vector3[perFace * 6];
            deformedVertices = new Vector3[restVertices.Length];
            var uvs = new Vector2[restVertices.Length];
            var triangles = new int[n * n * 6 * 6];
            int t = 0;

            for (int f = 0; f < 6; f++)
            {
                int start = f * perFace;
                for (int j = 0; j <= n; j++)
                {
                    for (int i = 0; i <= n; i++)
                    {
                        float a = -1f + 2f * i / n;
                        float b = -1f + 2f * j / n;
                        int index = start + j * (n + 1) + i;
                        restVertices[index] = normals[f] + axisU[f] * a + axisV[f] * b + Vector3.up;
                        uvs[index] = new Vector2((float)i / n, (float)j / n);
                    }
                }

                // Triangles must face outwards: cross(B - A, C - A) points along the face normal.
                Vector3 testA = restVertices[start];
                Vector3 testB = restVertices[start + n + 1];
                Vector3 testC = restVertices[start + 1];
                bool flip = Vector3.Dot(Vector3.Cross(testB - testA, testC - testA), normals[f]) < 0f;

                for (int j = 0; j < n; j++)
                {
                    for (int i = 0; i < n; i++)
                    {
                        int a = start + j * (n + 1) + i;
                        int b = a + 1;
                        int c = a + n + 1;
                        int d = c + 1;
                        if (!flip)
                        {
                            triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                            triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
                        }
                        else
                        {
                            triangles[t++] = a; triangles[t++] = b; triangles[t++] = c;
                            triangles[t++] = b; triangles[t++] = d; triangles[t++] = c;
                        }
                    }
                }
            }

            mesh.Clear();
            mesh.vertices = restVertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            GetComponent<MeshFilter>().sharedMesh = mesh;
            if (outline != null)
            {
                var outlineFilter = outline.GetComponent<MeshFilter>();
                if (outlineFilter != null)
                {
                    outlineFilter.sharedMesh = mesh;
                }
            }
        }

        /// <summary>Applies the current deformation to mesh, outline, glow and anchors.</summary>
        public void Rebuild()
        {
            if (mesh == null || restVertices == null)
            {
                BuildMesh();
            }

            for (int i = 0; i < restVertices.Length; i++)
            {
                deformedVertices[i] = Deform(restVertices[i]);
            }
            mesh.vertices = deformedVertices;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            UpdateOutline();
            UpdateGlow();
            UpdateAnchors();
        }

        void UpdateOutline()
        {
            if (outline == null)
            {
                return;
            }
            var outlineFilter = outline.GetComponent<MeshFilter>();
            if (outlineFilter != null && outlineFilter.sharedMesh != mesh)
            {
                outlineFilter.sharedMesh = mesh;
            }
            Vector3 centre = Deform(new Vector3(0f, 1f, 0f));
            outline.localScale = Vector3.one * outlineScale;
            outline.localPosition = centre * (1f - outlineScale);
            outline.localRotation = Quaternion.identity;

            var outlineRenderer = outline.GetComponent<Renderer>();
            if (outlineRenderer != null)
            {
                if (block == null)
                {
                    block = new MaterialPropertyBlock();
                }
                Color colour = Color.Lerp(outlineColor, outlineMagicColor, outlineTint) * (1f + glow * 2.5f);
                colour.a = 1f;
                outlineRenderer.GetPropertyBlock(block);
                block.SetColor(OutlineColorId, colour);
                outlineRenderer.SetPropertyBlock(block);
            }
        }

        void UpdateGlow()
        {
            var bodyRenderer = GetComponent<Renderer>();
            if (bodyRenderer == null)
            {
                return;
            }
            if (block == null)
            {
                block = new MaterialPropertyBlock();
            }
            Color linear = glowColor * (glow * glowIntensity);
            bodyRenderer.GetPropertyBlock(block);
            block.SetColor(EmissionColorId, linear.gamma);
            bodyRenderer.SetPropertyBlock(block);
        }

        void UpdateAnchors()
        {
            const float eps = 0.02f;
            for (int i = 0; i < anchors.Length; i++)
            {
                Anchor anchor = anchors[i];
                if (anchor == null || anchor.target == null)
                {
                    continue;
                }
                Vector3 p = anchor.restPosition;
                Vector3 n = anchor.restNormal.normalized;
                Vector3 tangent = anchor.restTangent.normalized;
                Vector3 deformedNormal = Deform(p + n * eps) - Deform(p - n * eps);
                Vector3 deformedTangent = Deform(p + tangent * eps) - Deform(p - tangent * eps);

                Quaternion rest = Quaternion.LookRotation(tangent, n);
                Quaternion deformed = Quaternion.LookRotation(deformedTangent, deformedNormal);
                anchor.target.localPosition = Deform(p);
                anchor.target.localRotation = deformed * Quaternion.Inverse(rest);
            }
        }
    }
}
