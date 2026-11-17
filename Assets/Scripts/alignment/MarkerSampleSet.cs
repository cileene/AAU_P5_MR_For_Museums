using System.Collections.Generic;
using UnityEngine;

namespace alignment
{
    /// <summary>
    /// Collects per-frame marker estimates and averages them robustly: takes the median, keeps only the samples
    /// close to it (inliers) and averages those. Small codes sometimes jump to a wrong pose (mostly a wrong depth);
    /// as long as the right pose is the majority, those frames are dropped instead of pulling the result.
    /// </summary>
    public class MarkerSampleSet
    {
        struct Sample
        {
            public Vector3 position; // marker world position
            public float yaw;        // room yaw, degrees
            public float distance;   // head -> marker, metres
        }

        readonly List<Sample> samples = new();
        readonly List<float> scratch = new();

        public int Count => samples.Count;

        public void Add(Vector3 markerPosition, float roomYaw, float headDistance) =>
            samples.Add(new Sample { position = markerPosition, yaw = roomYaw, distance = headDistance });

        /// <summary>
        /// Robust mean marker position and room yaw. Returns the number of inliers (0 if there are no samples).
        /// </summary>
        public int Estimate(float inlierDistance, float inlierAngle, out Vector3 markerPosition, out float roomYaw)
        {
            markerPosition = Vector3.zero;
            roomYaw = 0f;
            if (samples.Count == 0) return 0;

            var reference = samples[0].yaw;
            var medianPosition = new Vector3(
                Median(s => s.position.x), Median(s => s.position.y), Median(s => s.position.z));
            var medianYaw = reference + Median(s => Mathf.DeltaAngle(reference, s.yaw));

            var positionSum = Vector3.zero;
            var yawSum = 0f;
            var inliers = 0;
            foreach (var s in samples)
            {
                var dYaw = Mathf.DeltaAngle(medianYaw, s.yaw);
                if (Vector3.Distance(s.position, medianPosition) > inlierDistance || Mathf.Abs(dYaw) > inlierAngle) continue;
                positionSum += s.position;
                yawSum += dYaw;
                inliers++;
            }

            if (inliers == 0)
            {
                markerPosition = medianPosition;
                roomYaw = medianYaw;
                return 0;
            }
            markerPosition = positionSum / inliers;
            roomYaw = medianYaw + yawSum / inliers;
            return inliers;
        }

        /// <summary>Min / median / max head distance over all samples, for the log.</summary>
        public string DistanceSummary()
        {
            if (samples.Count == 0) return "-";
            scratch.Clear();
            foreach (var s in samples) scratch.Add(s.distance);
            scratch.Sort();
            return $"{scratch[0]:F2}/{scratch[scratch.Count / 2]:F2}/{scratch[^1]:F2} m";
        }

        float Median(System.Func<Sample, float> value)
        {
            scratch.Clear();
            foreach (var s in samples) scratch.Add(value(s));
            scratch.Sort();
            var n = scratch.Count;
            return n % 2 == 1 ? scratch[n / 2] : 0.5f * (scratch[n / 2 - 1] + scratch[n / 2]);
        }
    }
}
