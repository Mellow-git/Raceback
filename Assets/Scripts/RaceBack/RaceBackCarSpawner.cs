using UnityEngine;

namespace RaceBack
{
    /// <summary>
    /// Helper component to spawn a car at the track start position.
    /// Attach this to a GameObject in the scene and assign the car prefab.
    /// </summary>
    public class RaceBackCarSpawner : MonoBehaviour
    {
        [Header("Car Prefab")]
        [Tooltip("The car prefab to spawn on the track")]
        public GameObject carPrefab;

        [Header("Track Reference")]
        [Tooltip("Reference to TrackBuilder component that defines the track")]
        public TrackBuilder trackBuilder;

        [Header("Spawn Settings")]
        [Tooltip("Offset from track start position (in world space)")]
        public Vector3 spawnOffset = Vector3.zero;

        [Tooltip("Additional rotation offset")]
        public Vector3 rotationOffset = Vector3.zero;

        private GameObject spawnedCar;

        /// <summary>
        /// Spawn the car at the track start position.
        /// </summary>
        public void SpawnCar()
        {
            if (carPrefab == null)
            {
                Debug.LogError("RaceBackCarSpawner: Car prefab is not assigned!");
                return;
            }

            if (trackBuilder == null)
            {
                Debug.LogError("RaceBackCarSpawner: TrackBuilder is not assigned!");
                return;
            }

            // Get spawn position and rotation from track
            Vector3 spawnPos = trackBuilder.GetStartPosition() + spawnOffset;
            Quaternion spawnRot = trackBuilder.GetStartRotation() * Quaternion.Euler(rotationOffset);

            // Destroy existing car if any
            if (spawnedCar != null)
            {
                Destroy(spawnedCar);
            }

            // Spawn car
            spawnedCar = Instantiate(carPrefab, spawnPos, spawnRot);
            spawnedCar.name = "PlayerCar";

            Debug.Log($"RaceBackCarSpawner: Spawned car at {spawnPos}");
        }

        /// <summary>
        /// Get the spawned car GameObject.
        /// </summary>
        public GameObject GetSpawnedCar()
        {
            return spawnedCar;
        }

        // Auto-spawn on start if enabled
        private void Start()
        {
            if (carPrefab != null && trackBuilder != null)
            {
                SpawnCar();
            }
        }

        // Editor helper
        #if UNITY_EDITOR
        [ContextMenu("Spawn Car")]
        private void SpawnCarEditor()
        {
            SpawnCar();
        }
        #endif
    }
}

