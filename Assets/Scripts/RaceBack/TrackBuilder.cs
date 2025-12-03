using System.Collections.Generic;
using UnityEngine;

namespace RaceBack
{
    /// <summary>
    /// Builds a visual track from TrackData centerline points using road segment prefabs.
    /// </summary>
    public class TrackBuilder : MonoBehaviour
    {
        [Header("Track Data")]
        [Tooltip("Path to JSON file in Resources folder (e.g., 'Data/Tracks/silverstone_dev')")]
        public string trackResourcePath = "Data/Tracks/silverstone_dev";

        [Header("Road Prefab")]
        [Tooltip("Prefab to use for road segments. Should be a road mesh prefab (e.g., Road Straight 1)")]
        public GameObject roadSegmentPrefab;

        [Header("Track Settings")]
        [Tooltip("Scale factor for road segment length (adjust to match prefab size)")]
        public float segmentLengthScale = 1f;

        [Tooltip("Default road width if not specified in JSON")]
        public float defaultRoadWidth = 2.2f;

        [Tooltip("Position scale factor for track coordinates")]
        public float positionScale = 1f;

        [Tooltip("Number of samples per segment for Catmull-Rom smoothing")]
        public int samplesPerSegment = 6;

        [Tooltip("Parent object for all track segments (created automatically if null)")]
        public Transform trackParent;

        private TrackData loadedTrackData;
        private List<GameObject> spawnedSegments = new List<GameObject>();

        /// <summary>
        /// Load track data and build the track.
        /// </summary>
        public void BuildTrack()
        {
            if (roadSegmentPrefab == null)
            {
                Debug.LogError("TrackBuilder: Road segment prefab is not assigned!");
                return;
            }

            // Load track data
            loadedTrackData = TrackData.LoadFromResources(trackResourcePath);
            if (loadedTrackData == null)
            {
                Debug.LogError("TrackBuilder: Failed to load track data!");
                return;
            }

            // Clear existing segments
            ClearTrack();

            // Create parent if needed
            if (trackParent == null)
            {
                    GameObject parentObj = new GameObject("Track");
                    parentObj.transform.SetParent(transform);
                    trackParent = parentObj.transform;
            }

            // Build track from centerline points
            BuildTrackFromCenterline();

            Debug.Log($"TrackBuilder: Built track with {spawnedSegments.Count} segments");
        }

        /// <summary>
        /// Build track segments from smoothed centerline points using Catmull-Rom spline.
        /// </summary>
        private void BuildTrackFromCenterline()
        {
            if (loadedTrackData == null || loadedTrackData.centerline == null || loadedTrackData.centerline.Count < 2)
            {
                Debug.LogError("TrackBuilder: Invalid centerline data!");
                return;
            }

            // Get smoothed points using Catmull-Rom spline
            List<Vector3> points = loadedTrackData.GetSmoothedPoints(samplesPerSegment: samplesPerSegment, scale: positionScale);

            if (points == null || points.Count < 2)
            {
                Debug.LogError("TrackBuilder: Failed to generate smoothed points!");
                return;
            }

            // Get original centerline for width information
            List<TrackData.CenterlinePoint> originalPoints = loadedTrackData.centerline;
            int originalPointCount = originalPoints.Count;

            for (int i = 0; i < points.Count; i++)
            {
                Vector3 currentPos = points[i];
                Vector3 nextPos = points[(i + 1) % points.Count]; // Wrap around for closed loop

                // Calculate direction and distance
                Vector3 direction = (nextPos - currentPos).normalized;
                float distance = Vector3.Distance(currentPos, nextPos);

                if (distance < 0.001f)
                {
                    continue; // Skip zero-length segments
                }

                // Spawn road segment
                GameObject segment = Instantiate(roadSegmentPrefab, trackParent);
                segment.name = $"TrackSegment_{i}";

                // Position segment at midpoint
                Vector3 midpoint = (currentPos + nextPos) * 0.5f;
                segment.transform.position = midpoint;

                // Rotate segment to face direction
                if (direction != Vector3.zero)
                {
                    segment.transform.rotation = Quaternion.LookRotation(direction);
                }

                // Scale segment length to match distance
                float scaleFactor = distance * segmentLengthScale;
                Vector3 currentScale = segment.transform.localScale;
                segment.transform.localScale = new Vector3(
                    currentScale.x,
                    currentScale.y,
                    currentScale.z * scaleFactor
                );

                // Get width from original centerline points
                // Map smoothed point index back to original segment
                int originalSegmentIndex = (i / samplesPerSegment) % originalPointCount;
                int nextOriginalSegmentIndex = ((i / samplesPerSegment) + 1) % originalPointCount;

                TrackData.CenterlinePoint currentPoint = originalPoints[originalSegmentIndex];
                TrackData.CenterlinePoint nextPoint = originalPoints[nextOriginalSegmentIndex];

                // Scale width if needed (assuming prefab has appropriate width)
                float avgWidth = (currentPoint.width_m + nextPoint.width_m) * 0.5f;
                if (avgWidth > 0 && Mathf.Abs(avgWidth - defaultRoadWidth) > 0.1f)
                {
                    float widthScale = avgWidth / defaultRoadWidth;
                    Vector3 widthScaleVec = new Vector3(widthScale, 1f, 1f);
                    segment.transform.localScale = Vector3.Scale(segment.transform.localScale, widthScaleVec);
                }

                spawnedSegments.Add(segment);
            }
        }

        /// <summary>
        /// Clear all spawned track segments.
        /// </summary>
        public void ClearTrack()
        {
            foreach (GameObject segment in spawnedSegments)
            {
                if (segment != null)
                {
                    #if UNITY_EDITOR
                    if (!Application.isPlaying)
                    {
                        DestroyImmediate(segment);
                    }
                    else
                    {
                        Destroy(segment);
                    }
                    #else
                    Destroy(segment);
                    #endif
                }
            }
            spawnedSegments.Clear();

            if (trackParent != null)
            {
                #if UNITY_EDITOR
                if (!Application.isPlaying)
                {
                    // Editor mode: destroy all children immediately
                    while (trackParent.childCount > 0)
                    {
                        DestroyImmediate(trackParent.GetChild(0).gameObject);
                    }
                }
                else
                {
                    // Play mode: destroy normally
                    foreach (Transform child in trackParent)
                    {
                        Destroy(child.gameObject);
                    }
                }
                #else
                foreach (Transform child in trackParent)
                {
                    Destroy(child.gameObject);
                }
                #endif
            }
        }

        /// <summary>
        /// Get the loaded track data.
        /// </summary>
        public TrackData GetTrackData()
        {
            return loadedTrackData;
        }

        /// <summary>
        /// Get spawn position for car (first centerline point).
        /// </summary>
        public Vector3 GetStartPosition()
        {
            if (loadedTrackData == null || loadedTrackData.centerline == null || loadedTrackData.centerline.Count == 0)
            {
                return Vector3.zero;
            }

            TrackData.CenterlinePoint firstPoint = loadedTrackData.centerline[0];
            return new Vector3(firstPoint.x_m, 0f, firstPoint.y_m);
        }

        /// <summary>
        /// Get spawn rotation for car (facing first segment direction).
        /// </summary>
        public Quaternion GetStartRotation()
        {
            if (loadedTrackData == null || loadedTrackData.centerline == null || loadedTrackData.centerline.Count < 2)
            {
                return Quaternion.identity;
            }

            TrackData.CenterlinePoint firstPoint = loadedTrackData.centerline[0];
            TrackData.CenterlinePoint secondPoint = loadedTrackData.centerline[1];

            Vector3 firstPos = new Vector3(firstPoint.x_m, 0f, firstPoint.y_m);
            Vector3 secondPos = new Vector3(secondPoint.x_m, 0f, secondPoint.y_m);
            Vector3 direction = (secondPos - firstPos).normalized;

            return Quaternion.LookRotation(direction);
        }

        // Editor helper: Build track in editor mode
        #if UNITY_EDITOR
        [ContextMenu("Build Track")]
        private void BuildTrackEditor()
        {
            BuildTrack();
        }

        [ContextMenu("Clear Track")]
        private void ClearTrackEditor()
        {
            ClearTrack();
        }
        #endif
    }
}

