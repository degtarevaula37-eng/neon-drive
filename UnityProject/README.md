# NEON DRIVE — Unity project

Unity implementation is being developed alongside the original browser prototype.

## Project structure

```
UnityProject/
  Assets/
    Editor/
      Sprint1SceneBuilder.cs
      AndroidBuild.cs
    Scripts/
      AI/TrafficVehicleAI.cs
      Graphics/TextureAtlasGenerator.cs
      Input/MobileInputManager.cs
      Race/RaceProgressManager.cs
      Race/RaceHUD.cs
      Vehicle/ArcadeCarController.cs
      Vehicle/CarInputBridge.cs
      Vehicle/FollowCarCamera.cs
      Vehicle/VehiclePreset.cs
    NeonDriveGenerated/       # created by the scene builder
      Textures/
      Sprint1_Drive.unity
```

## Generate the first playable scene

1. Open the `UnityProject` folder as a Unity 2022.3 LTS project.
2. Allow Unity to import the scripts and packages.
3. In the Unity menu select **RacingGame → Build Sprint 1 Scene**.
4. Open `Assets/NeonDriveGenerated/Sprint1_Drive.unity` if it is not already open.
5. Press Play. On desktop use WASD / arrow keys, Space for handbrake and Left Shift for nitro. On a touch device use the on-screen controls.

The scene builder creates a road, a four-WheelCollider player car, a follow camera, directional light, generated asphalt PBR texture set and touch HUD. The generated normal map is produced from a Sobel height gradient.

## Android APK from GitHub Actions

The workflow **Build Unity Android APK** is configured to create an ARM64 APK. Unity requires a valid license for CI:

1. In Unity Hub activate a Unity Personal license for your Unity account.
2. Export the license file using Unity's supported license activation process.
3. In the GitHub repository open **Settings → Secrets and variables → Actions → New repository secret**.
4. Create a secret named `UNITY_LICENSE` and paste the license file contents as its value.
5. Run **Actions → Build Unity Android APK → Run workflow**.

Do not commit the license file or paste it into chat. After a successful run, download the `neon-drive-unity-android` artifact and extract `NeonDrive.apk`.

## Sprint 2 systems added

- Traffic vehicle AI that follows waypoint routes and slows for obstacles.
- Ordered checkpoints, lap progression, race timer and finish event.
- Runtime race HUD for lap, checkpoint and elapsed time.
- ScriptableObject vehicle presets for drivetrain and handling tuning.

These are reusable foundations; the generated Sprint 1 scene does not yet place a full traffic population or race route automatically.

## Six-sprint roadmap

1. Vehicle foundation, procedural PBR textures, mobile input and generated test scene.
2. Vehicle presets, traffic AI and race progression foundations.
3. Garage, upgrade progression, paint and visual customization.
4. Open world, traffic population, pooling and visibility optimization.
5. Race modes, AI opponents, drift scoring, radar and rewards.
6. Mobile polish, audio, performance profiles and Android/iOS builds.

The root `.gitignore` excludes Unity's generated Library, Temp, Obj, Build, Logs and UserSettings folders.
