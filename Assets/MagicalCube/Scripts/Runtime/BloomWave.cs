using UnityEngine;

namespace MagicalCube
{
    /// <summary>
    /// Environmental animation of the finale: a single animated radius expands from the
    /// wand swing and every flower or crystal pops up (with overshoot) when the wave
    /// front reaches it.
    /// </summary>
    [ExecuteAlways]
    public class BloomWave : MonoBehaviour
    {
        [Tooltip("Radius of the magic wave in metres (animated by Timeline).")]
        public float radius;
        public Vector3 center = Vector3.zero;
        public Item[] items = new Item[0];

        [System.Serializable]
        public class Item
        {
            public Transform target;
            public Vector3 baseScale = Vector3.one;
            [Tooltip("Wave distance (m) over which the item grows to full size.")]
            public float growDistance = 2.5f;
        }

        void LateUpdate()
        {
            Apply();
        }

        void OnDidApplyAnimationProperties()
        {
            Apply();
        }

        void Apply()
        {
            for (int i = 0; i < items.Length; i++)
            {
                Item item = items[i];
                if (item == null || item.target == null)
                {
                    continue;
                }
                Vector3 offset = item.target.position - center;
                offset.y = 0f;
                float progress = Mathf.Clamp01((radius - offset.magnitude) / Mathf.Max(0.01f, item.growDistance));
                float scale = progress <= 0f ? 0f : EaseOutBack(progress);
                item.target.localScale = item.baseScale * scale;
            }
        }

        static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = x - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }
    }
}
