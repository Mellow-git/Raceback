# RaceBack - Track Loading System for Unity

This repository contains the **RaceBack** namespace implementation that adds track loading and visualization capabilities to Unity racing games.

## Overview

RaceBack provides a clean, modular system for:
- Loading track data from JSON files via Unity's Resources system
- Building visual tracks from centerline points using road segment prefabs
- Smooth track generation using Catmull-Rom spline interpolation
- Easy car spawning at track start positions

## Features

- ✅ **JSON Track Loading**: Load track data from JSON files in Unity Resources
- ✅ **Catmull-Rom Spline Smoothing**: Generate smooth, curved tracks from sparse centerline points
- ✅ **Closed Loop Support**: Automatically handles track loops
- ✅ **Configurable Smoothing**: Adjust samples per segment and position scaling
- ✅ **Road Width Support**: Preserves track width information from JSON data
- ✅ **Editor Integration**: Context menu helpers for testing in Unity Editor

## Files Structure

```
Assets/
├── Resources/
│   └── Data/
│       └── Tracks/
│           └── silverstone_dev.json          # Track data file
└── Scripts/
    └── RaceBack/
        ├── TrackData.cs                       # Data model and JSON loading
        ├── TrackBuilder.cs                    # Track visualization builder
        └── RaceBackCarSpawner.cs              # Car spawning helper
```

## Track JSON Format

The track JSON file should have the following structure:

```json
{
  "meta": {
    "track_id": "track_name",
    "name": "Track Name",
    "country": "Country",
    "location": "Location",
    "length_m": 457.54,
    "turns": 18,
    "direction": "clockwise",
    "elevation_change_m": 0.0
  },
  "centerline": [
    {
      "x_m": 0.0,
      "y_m": 0.0,
      "segment_index": 0,
      "width_m": 2.2
    },
    ...
  ]
}
```

## Usage

### 1. Setup TrackBuilder

1. Create an empty GameObject in your scene (e.g., "TrackManager")
2. Add the `TrackBuilder` component
3. Assign a road segment prefab (e.g., from `Assets/BrokenVector/LowPolyRoadPack/Prefabs/`)
4. Set `Track Resource Path` to: `Data/Tracks/silverstone_dev`
5. Adjust `Samples Per Segment` (default: 6) and `Position Scale` (default: 1.0) as needed
6. Right-click the component → "Build Track" to test in editor

### 2. Setup Car Spawning (Optional)

1. Add `RaceBackCarSpawner` component to a GameObject
2. Assign the `TrackBuilder` reference
3. Assign a car prefab
4. The car will spawn automatically at track start when you play

## Catmull-Rom Spline Interpolation

The system uses Catmull-Rom spline interpolation to generate smooth curves between centerline points:

- **Static Method**: `TrackData.CatmullRom(p0, p1, p2, p3, t)` - Interpolates between p1 and p2
- **Smoothing**: `TrackData.GetSmoothedPoints(samplesPerSegment, scale)` - Generates smoothed point list
- **Closed Loop**: Automatically wraps around to create seamless loops

## Integration Notes

- All code is in the `RaceBack` namespace to avoid conflicts
- No existing gameplay code is modified
- Compatible with Unity 2020.3+ projects
- Uses Unity's standard coordinate system (Y-up, X/Z for ground plane)

## License

This code is provided as-is for integration with Unity racing game projects.

