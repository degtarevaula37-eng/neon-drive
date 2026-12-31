# NEON DRIVE — Unity project

Unity implementation is being developed alongside the original browser prototype.

## Sprint 1 layout

```
UnityProject/
  Assets/
    Editor/
      Sprint1SceneBuilder.cs
    Scripts/
      Graphics/
        TextureAtlasGenerator.cs
      Input/
        MobileInputManager.cs
      Vehicle/
        ArcadeCarController.cs
        CarInputBridge.cs
        FollowCarCamera.cs
    NeonDriveGenerated/       # created by the scene builder
      Textures/
      Sprint1_Drive.unity
```

## Generate the first playable scene

1. Open the `UnityProject` folder as a Unity 2022.3 LTS project.
2. Allow Unity to import the scripts.
3. In the Unity menu select **RacingGame → Build Sprint 1 Scene**.
4. Open `Assets/NeonDriveGenerated/Sprint1_Drive.unity` if it is not already open.
5. Press Play. On desktop use WASD / arrow keys, Space for handbrake and Left Shift for nitro. On a touch device use the on-screen controls.

The scene builder creates a road, a four-WheelCollider player car, a follow camera, directional light, generated asphalt PBR texture set and touch HUD. The generated normal map is produced from a Sobel height gradient.

## Six-sprint roadmap

1. Vehicle foundation, procedural PBR textures, mobile input and generated test scene.
2. ScriptableObject vehicle presets and the eight-car roster.
3. Garage, upgrade progression, paint and visual customization.
4. Open world, traffic, pooling and visibility optimization.
5. Race modes, AI opponents, drift scoring, radar and rewards.
6. Mobile polish, audio, performance profiles and Android/iOS builds.

The root `.gitignore` excludes Unity's generated Library, Temp, Obj, Build, Logs and UserSettings folders.
