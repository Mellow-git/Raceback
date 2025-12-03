using System;
using System.Collections.Generic;
using UnityEngine;

namespace RaceBack
{
    /// <summary>
    /// Data model for track JSON files.
    /// Matches the structure of silverstone_dev.json.
    /// </summary>
    [Serializable]
    public class TrackData
    {
        [Serializable]
        public class TrackMeta
        {
            public string track_id;
            public string name;
            public string country;
            public string location;
            public float length_m;
            public int turns;
            public string direction;
            public float elevation_change_m;
        }

        [Serializable]
        public class CenterlinePoint
        {
            public float x_m;
            public float y_m;
            public int segment_index;
            public float width_m;
        }

        public TrackMeta meta;
        public List<CenterlinePoint> centerline;

        /// <summary>
        /// Load track data from a JSON file in Resources.
        /// </summary>
        /// <param name="resourcePath">Path relative to Resources folder (e.g., "Data/Tracks/silverstone_dev")</param>
        /// <returns>Loaded TrackData or null if failed</returns>
        public static TrackData LoadFromResources(string resourcePath)
        {
            TextAsset jsonAsset = Resources.Load<TextAsset>(resourcePath);
            if (jsonAsset == null)
            {
                Debug.LogError($"Failed to load track JSON from Resources: {resourcePath}");
                return null;
            }

            try
            {
                TrackData data = JsonUtility.FromJson<TrackData>(jsonAsset.text);
                if (data == null || data.centerline == null || data.centerline.Count == 0)
                {
                    Debug.LogError($"Invalid track data in {resourcePath}");
                    return null;
                }

                Debug.Log($"Loaded track: {data.meta?.name ?? "Unknown"} ({data.centerline.Count} centerline points)");
                return data;
            }
            catch (Exception e)
            {
                Debug.LogError($"Error parsing track JSON from {resourcePath}: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// Get centerline point as Unity Vector3 (x_m, 0, y_m).
        /// Unity uses Y-up, so y_m becomes Z in Unity space.
        /// </summary>
        public Vector3 GetCenterlinePointWorldPosition(int index)
        {
            if (index < 0 || index >= centerline.Count)
            {
                Debug.LogWarning($"Centerline index {index} out of range");
                return Vector3.zero;
            }

            CenterlinePoint point = centerline[index];
            return new Vector3(point.x_m, 0f, point.y_m);
        }

        /// <summary>
        /// Get all centerline points as Unity Vector3 array.
        /// </summary>
        public Vector3[] GetAllCenterlinePoints()
        {
            Vector3[] points = new Vector3[centerline.Count];
            for (int i = 0; i < centerline.Count; i++)
            {
                points[i] = GetCenterlinePointWorldPosition(i);
            }
            return points;
        }

        /// <summary>
        /// Catmull-Rom spline interpolation helper.
        /// Interpolates between p1 and p2 using p0 and p3 as control points.
        /// </summary>
        /// <param name="p0">First control point</param>
        /// <param name="p1">Start point (t=0)</param>
        /// <param name="p2">End point (t=1)</param>
        /// <param name="p3">Second control point</param>
        /// <param name="t">Interpolation parameter in [0,1]</param>
        /// <returns>Interpolated Vector3 position</returns>
        public static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            // Catmull-Rom spline formula
            // P(t) = 0.5 * ((2*P1) + (-P0 + P2)*t + (2*P0 - 5*P1 + 4*P2 - P3)*t^2 + (-P0 + 3*P1 - 3*P2 + P3)*t^3)
            float t2 = t * t;
            float t3 = t2 * t;

            return 0.5f * (
                (2f * p1) +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3
            );
        }

        /// <summary>
        /// Generate smoothed track points using Catmull-Rom spline interpolation.
        /// Treats the track as a closed loop (last segment loops back to start).
        /// </summary>
        /// <param name="samplesPerSegment">Number of interpolated points per original segment</param>
        /// <param name="scale">Scale factor to apply to positions</param>
        /// <returns>List of smoothed Vector3 positions</returns>
        public List<Vector3> GetSmoothedPoints(int samplesPerSegment, float scale)
        {
            if (centerline == null || centerline.Count < 2)
            {
                Debug.LogWarning("TrackData: Cannot smooth track with less than 2 points");
                return new List<Vector3>();
            }

            List<Vector3> smoothedPoints = new List<Vector3>();
            int pointCount = centerline.Count;

            // Convert all centerline points to Vector3
            Vector3[] points = new Vector3[pointCount];
            for (int i = 0; i < pointCount; i++)
            {
                points[i] = GetCenterlinePointWorldPosition(i) * scale;
            }

            // For each segment between point i and i+1, generate samplesPerSegment interpolated points
            for (int i = 0; i < pointCount; i++)
            {
                // Get control points for Catmull-Rom (treating track as closed loop)
                Vector3 p0 = points[(i - 1 + pointCount) % pointCount]; // Previous point (wrapped)
                Vector3 p1 = points[i];                                 // Current point (start of segment)
                Vector3 p2 = points[(i + 1) % pointCount];              // Next point (end of segment)
                Vector3 p3 = points[(i + 2) % pointCount];              // Point after next (wrapped)

                // Generate samplesPerSegment points for this segment
                for (int j = 0; j < samplesPerSegment; j++)
                {
                    float t = j / (float)samplesPerSegment;
                    Vector3 interpolated = CatmullRom(p0, p1, p2, p3, t);
                    smoothedPoints.Add(interpolated);
                }
            }

            return smoothedPoints;
        }
    }
}

