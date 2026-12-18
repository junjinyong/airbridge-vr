# AirBridge VR

[한국어](README.md) · **English** ｜ [Run the demo](#running-the-demo) · [Flight Challenge](#playing-flight-challenge) · [Controls](#controls) · [Development](#development)

## Overview

AirBridge is a **VR training simulator for drone pilots in South Korea’s 119 emergency service**. Pilots practice an entire delivery mission, from the initial dispatch call to the handover of emergency supplies in a mountain village. Flying again under the same conditions lets pilots compare how different routes and braking points affect delivery time and touchdown speed.

AirBridge was [Team 5](#credits)’s final project for **Introduction to VR/AR and Practice (001)** at Seoul National University in Fall 2026. We learned how to design exercises and feedback for new pilots, turn that training program into a VR app in Unity and test it on the headset.

You can play the same mission on **Meta Quest 3** with the headset’s controllers or on **PC** with a keyboard and mouse.

[Short demo (2 min 55 sec)](https://youtu.be/M8v242bW-lM) · [Full demo with the tutorial and a second attempt](https://youtu.be/PWIDThU6NdQ) · [Final presentation](https://youtu.be/XOGXkT_6Yiw)

<p>
  <img src="docs/images/solgae-supplies.jpg" width="32%" alt="Pointing at a kit in the operations center to see what it’s for">
  <img src="docs/images/solgae-pass.jpg" width="32%" alt="Flying to the right of the power lines in the mountain pass">
  <img src="docs/images/solgae-delivery.jpg" width="32%" alt="A resident approaching the drone in the first yard">
</p>

## How AirBridge works

### Features

- **Supply selection and loading.** We paired spoken dispatch orders with a description of each kit. If the pilot picks the wrong kit, dispatch repeats what the resident needs and the pilot can choose again.
- **Flight training and payload.** The tutorial and the delivery mission use the same flight model. Pilots can repeat the same maneuvers with an empty drone and a loaded one to feel how the extra weight slows acceleration and climb.
- **Mountain flight.** Rain and fog reduce visibility, and crosswinds push the drone off course. Weather changes and obstacles occur at fixed points along the route so pilots can try different responses to the same conditions.
- **Feedback after each attempt.** A successful flight ends with the delivery time and touchdown speeds at both stops. If the mission fails, the simulator explains what went wrong and suggests what to try next.

### Technology and design

The PC and Quest 3 versions share the same [flight model and mission logic](docs/project/architecture.md). We adapted the controls and display layout to each platform so pilots can train under the same conditions on either device.

| Technology | Why we chose it |
| --- | --- |
| Unity 6.3 LTS · C# · Universal Render Pipeline (URP) | We build both apps from one project and can adjust the cost of rendering forests and terrain to suit the headset. |
| OpenXR · Unity Input System | We track the headset and both controllers and translate controller and keyboard input into the same flight commands. |
| Unity Rigidbody · PID control | The controller adjusts thrust at each rotor based on the difference between target and actual velocity. Mass and inertia affect how the aircraft accelerates and brakes. |

One challenge in VR was **keeping pilots oriented when they turn their heads**. A nose marker fixed to the center of the view makes the drone appear to turn with the pilot’s head. We anchored the marker on the [flight display](#reading-the-flight-display) to the direction the nose points. A separate cue shows the drone’s actual direction of travel when a crosswind pushes it off course.

### Future work

- **Battery model.** The current estimate uses flight time and altitude gained. We have yet to model how payload affects power consumption or what the aircraft does when the battery runs out.
- **First-aid guidance.** The mission ends when the residents receive their supplies. [Extending the scenario](docs/project/requirements-review.md#남아-있는-일) to cover how to use the supplies would require expert review of the instructions.

## The mission

As a 119 drone pilot, your mission is to **deliver emergency supplies to two households in a single trip**. Your destination is Solgae Village, a fictional settlement in the mountains of Gangwon Province, South Korea. Load what each resident needs, fly through bad weather over a mountain pass, then use clues from dispatch to identify the two homes and land at each in turn.

### Preparing at the operations center

You decide what to bring to the first resident. When you pick up the phone at the operations center, dispatch tells you they’re soaked from the rain and shivering. Read the descriptions on the shelf and choose the most suitable kit. Dispatch has already specified the medicine kit for the second household. Load both kits onto the drone and take the pilot’s seat.

### Crossing the mountains

On the way over the pass, **correct for the crosswind and avoid the obstacles in the valley**. Rain and fog limit your view beyond the first ridge. As the rain eases, a crosswind picks up. Even with the nose pointing straight down the road, the drone can drift sideways. Use the road below to judge how far you’ve drifted and correct your course.

You must fly through the first orange frame beneath the flock to make deliveries in the village. Look ahead to the power lines beyond the flock and decide when to climb again. The second frame marks a suggested route around the right side of the towers.

### Finding the two homes and handing over the supplies

**Identify each landing site by matching the clues from dispatch to landmarks on the ground.** The red guidance line ends at the edge of the village. Several roofs look alike, so check the surrounding buildings and roads and look for a resident waving. If you’re unsure which house to approach, ask dispatch for another clue.

After landing in the first yard, release the kit and watch the resident collect it before taking off again. At the second yard, land safely and the resident will collect the remaining supplies to complete the mission.

## Running the demo

**On PC, you can play directly in the Unity Editor.** For Quest 3, build the same scene as an Android app and install it on the headset. The repository includes the models, terrain, English voice tracks and captions. You’ll need to build the standalone executable or Android installation package (APK) separately.

### Requirements and tested platforms

- **Development environment.** Use Unity Hub and [Unity 6000.3.24f1 LTS](ProjectSettings/ProjectVersion.txt). Unity needs an internet connection to download the [packages](Packages/manifest.json) on first launch.
- **PC.** Use a keyboard and mouse. We developed on Ubuntu and tested both the Linux Editor and the standalone x86-64 Linux build. We’ve documented [how to build for Windows](docs/project/development.md#windows-보관본) but haven’t verified that build on Windows.
- **Quest 3.** Use both Touch controllers. We recorded both demos on the headset running the standalone Android app (ARM64, IL2CPP, Vulkan, OpenXR). In Unity Hub, add **Android Build Support**, **Android SDK & NDK Tools** and **OpenJDK** to the same Editor installation to build the app. A first install requires developer mode and a USB data cable.

### Setting up the project and playing on PC

1. Clone [the repository](https://github.com/junjinyong/airbridge-vr) or choose **Code → Download ZIP** and extract the archive.

   ```bash
   git clone https://github.com/junjinyong/airbridge-vr.git
   cd airbridge-vr
   ```

2. In Unity Hub, install the Editor version listed above. Choose **Add project from disk** and open the folder containing `Assets`, `Packages` and `ProjectSettings`. Wait for Unity to install the packages and import the assets.
3. Choose **AirBridge → Rescue Mission → Open Full Demo** from the Editor menu. This opens the [`RescueMission` scene](Assets/_AirBridge/Scenes/RescueMission.unity) with the full mission.
4. Press **Play** and click the **Game** view. You’re ready when you see the **Solgae Village** menu. Press **Play** again to stop.

For a standalone Linux build, exit Play mode and choose **AirBridge → Rescue Mission → Build Flight Challenge Linux demo**. Once the build finishes, [run it fullscreen](docs/project/development.md#pc-데모-실행) from the repository root.

```bash
./Artifacts/Builds/RescueMission/FlightChallenge/Linux/AirBridge.x86_64 -screen-fullscreen 1
```

### Installing and playing on Quest 3

**Connect the headset to your PC for installation only.** If the app is installed, go to step 4. The commands below are for a first installation. To remove an older build and its app data before reinstalling, follow the [replacement procedure](docs/project/development.md#quest-검증-시점과-연결).

1. With the project open and Play mode off, choose **AirBridge → Rescue Mission → Build Quest APK**. If you already have an APK, skip the build and use its path below.
2. Enable developer mode on the Quest, connect it over USB and allow **USB debugging** in the headset. Make sure the Android SDK’s `platform-tools` directory is on your PATH so you can run `adb` from the repository root. Once the first command lists the headset as `device`, run the second to install the app.

   ```bash
   adb devices -l
   adb -d install Artifacts/Builds/RescueMission/Android/AirBridgeRescueMission.apk
   ```

3. When you see `Success`, unplug the USB cable.
4. On the headset, open **Library → Unknown Sources → AirBridge Workflow Demo**. To show the flight on another screen, see [casting and recording](docs/project/development.md#quest-시연-화면과-녹화).

### Your first flight

Choose **Start Mission** for your first run. Left-click on PC or point with the right controller and squeeze the trigger on Quest. Once you take the pilot’s seat, you get an untimed practice flight with both kits on board. To skip it, hold `Space` on PC or the right grip on Quest for 1.5 seconds before the practice takeoff.

**You have four minutes for the delivery flight.** The clock starts when you take off after training and stops once you land safely in the second yard. It keeps running while the first resident collects the package.

### Playing Flight Challenge

In **Flight Challenge**, you learn to fly an empty drone, then race through the mountain pass and land on a village bullseye. We added this game after submitting the course project, so it does not appear in the videos or the submitted APK. Build the current source and select **Flight Challenge** from the start menu.

1. **Tutorial** teaches the basic controls. To skip it, hold `Space` or the right grip for 1.5 seconds before takeoff.
2. **Free Flight** gives you unlimited time to explore. Fly through orange gates from either side or practice fine control by collecting coins. Practice totals do not count toward your score. Land back on the launch pad or hold `Enter` or left `X` for 1.5 seconds to move on.
3. **Score Challenge** starts in first person. Hold `E` or push the right stick up through the countdown to take off. Earn up to 1,000 points based on how many of the 100 coins you collect, how fast you fly and how close you land to the center of the target. After a crash, release the controls to resume at the last checkpoint with a 50-point penalty.

To go straight to the race, **release the button** after skipping the Tutorial, then hold it again for 1.5 seconds before your first Free Flight takeoff. Once you’ve taken off, `Space` and the right grip act as brakes.

Open **Leaderboard** from the start menu to see the five best scores and the total number of completed runs on this device. Tied scores share a rank. If two runs tie for the last slot, the earlier one keeps it. [Scoring and local records](docs/project/development.md#flight-challenge)

- **Enter a name** when prompted. Use up to eight letters (A–Z) or digits. Press `Enter` on PC or select **Save** on the Quest virtual keyboard. Skip to keep the name `PILOT`.
- **On the results screen**, choose to retry, return to free flight or open the main menu. On PC, click or use `A` and `D` followed by `Enter`. On Quest, point and pull the right trigger, or choose with the left stick and press left `X`.

## Controls

### Walking and picking up objects

On PC, walk with `WASD` and look around with the mouse. Move close to an object, line it up with the crosshair and left-click. On Quest, walk with the left stick and turn with the right stick. Point the right controller at the object and squeeze the trigger with your index finger.

Orange outlines mark the objects you can select. The one you’re pointing at turns green. Select a kit, then select the drone to load it. While choosing supplies, pick up the phone again to replay the call. Once both kits are on board, select the pilot’s seat and press `Enter` or `X` on the left controller to start training.

During training, **LISTEN** means the flight controls are temporarily disabled while the instructor speaks. When you see **RELEASE**, let go of the keys or sticks.

### Moving and turning the drone

The nose determines which way is forward. To keep the shed in front of you while moving over to a yard on the right, slide the drone sideways without turning it.

- **Move horizontally.** On PC, use `W` and `S` to fly forward and backward, and `A` and `D` to move left and right. On Quest, push the left stick in the direction you want to move.
- **Turn the nose.** Press `←` or `→` on PC, or move the right stick left or right on Quest. The next time you fly forward, you’ll follow the new heading.
- **Take off and change altitude.** Press `E` to climb and `Q` to descend on PC. On Quest, push the right stick up to climb or pull it down to descend.

### Looking around and using the radio

On Quest, you can turn your head without turning the drone. On PC, hold the right mouse button and move the mouse to look around. Press `V` to face forward again. Switch between the onboard camera and a third-person view with `C` or `B` on the right controller.

On PC, use `↑` and `↓` to look up and down in first person. In third person, the same keys raise and lower the camera as it orbits the drone. On Quest, hold the left trigger and move the right stick up or down to adjust the third-person camera height.

During the delivery flight, press `T` or tap the right trigger to replay the dispatch message. If you’re having trouble finding a house, press `G` or hold the right trigger for at least 0.7 seconds to ask for another clue.

### Reading the flight display

At [1:47 in the short demo](https://youtu.be/M8v242bW-lM?t=107), the pilot is passing to the right of the power lines. The large orange rectangle marks the way around them. Use the head-up display (HUD) to compare **where the drone points with where it’s moving**.

![Quest 3 recording with a blue diamond to the right of the 018-degree heading, speed and height on the left, and the village map on the right.](docs/images/solgae-hud.jpg)

- **Top.** `HDG 018°` means the nose points 18° east of north. The blue diamond falls between 30° and 45°, so the drone is traveling to the right of its heading. The timer shows `3:12` remaining.
- **Center.** The thick green line marks the horizon. A white wing symbol shows the direction and tilt of the aircraft. When the nose falls outside the display area, the symbol becomes an arrow. In this frame, look down and to the left to find the nose again.
- **Left.** The current objective and delivery count sit above the instruments. `SPEED` is horizontal speed (8.3 m/s). `HEIGHT` is the distance to the ground directly below (18.2 m). On approach, `VERTICAL` replaces the speed reading. A negative value means you’re descending.
- **Right.** North is up on the map. The white triangle marks the drone and the green circle shows the village search area. `LINK WEAK 1s` means the signal is weak and the position shown is a second old.

The radio controller at the bottom shows your inputs. By default, the smaller button diagram at bottom left appears only during training. To see it during the delivery flight on Quest as in the video, choose **Settings → Input overlay → Auto**. You can also change turn sensitivity, caption size and the camera view at takeoff in Settings.

### Braking and landing

The drone keeps moving after you release the controls. As you approach a yard, **come to a stop before descending slowly**.

1. Hold `Space` or the right grip early enough to stop over the red landing circle. On the return to the practice pad during training, a dotted circle predicts where you’ll stop. It stays fixed on the ground once you start braking.
2. **Release the brake** and descend. Close to the ground, hold left `Shift` while pressing `Q` on PC. On Quest, squeeze the left grip while pulling the right stick down. Holding the right grip will keep you from descending.
3. Once you’ve landed in the first yard, press `Enter` or the left controller’s `X` button to unload. After the resident collects the kit, press `E` or push the right stick up to take off again. At the second stop, the resident collects the medicine automatically after a safe landing.

If the flight ends in failure, the screen explains what happened and what to try next. Tap `R` or `A` on the right controller to retry the delivery flight with both kits loaded. Hold the same button for 1.2 seconds to return to the opening menu. [Full controls and settings guide](docs/project/development.md#구조-임무-데모)

## Development

Regular development ended with the course project. For future fixes and features, here’s how teammates and coding agents can reproduce the same issue and check the result together.

### Working with a coding agent

1. Create a branch for one change from an up-to-date `main`. Open `RescueMission` for the full mission, `Part2Flight` to isolate flight behavior or `RescuePractice` to combine different dispatch and delivery scenarios in Inje. Check the [scenario](docs/project/scenarios/mountain-dispatch.md) and [test history](docs/project/status.md).
2. Work directly in Unity or tell Codex CLI **which scene to open, what to do and what you expect to happen**. For example, “On the return to the practice pad, check that the dotted circle stays fixed on the ground once I start braking.”
3. The agent reads [AGENTS.md](AGENTS.md) and uses the [official Unity plugin, Unity CLI and Pipeline](docs/project/development.md#codex-cli와-unity-cli의-역할) to reproduce and test the behavior in the open Editor. When someone is playing, the agent waits for them to hand back control before switching scenes or editing code. A teammate repeats the same steps and checks comfort and readability in the headset.

### Pull request checklist

- [ ] Run the relevant [automated tests](docs/project/development.md#솔개마을-pr-검증) and repeat the same steps on PC before and after the change.
- [ ] Test major features and changes to tracking, controllers or display layout on Quest 3. Note anything you couldn’t verify.
- [ ] Include code, scenes, required assets and their `.meta` files. Leave out SDKs, account details, caches, builds and logs under `Artifacts/`.
- [ ] When behavior changes, update the [requirements checklist](docs/project/requirements-review.md) and both language editions of the README together.

In your [pull request](docs/project/development.md#github-협업), explain the reason for the change, how to reproduce it and which scenes and devices you tested. After the merge, check for unpublished work before deleting the local and remote branches.

### Outside contributions and code of conduct

If you find a bug, [open an issue](https://github.com/junjinyong/airbridge-vr/issues) with your environment, the steps to reproduce it and what you expected and observed. To contribute a fix, fork the repository and open a pull request from your branch to `main`. For changes that span several scenes or shared settings, we recommend discussing the scope in an issue first.

Respect contributors of all backgrounds and experience levels. Base reviews on the code and on results others can reproduce. Avoid insults and discriminatory language. Remove account details and device identifiers before sharing logs or recordings.

## Credits

Team 5, College of Engineering, Seoul National University

[Project proposal](docs/project/proposal.pdf) · [Final report](docs/project/report.pdf) · [Presentation slides](docs/project/slides.pdf) · [Submission record and grading criteria](docs/project/evaluation.md)

| Name | Student ID | Department |
| --- | --- | --- |
| Hyunsu Go (team lead) | 2021-16746 | Mechanical Engineering |
| Jinyong Jun | 2021-11566 | Computer Science and Engineering |
| Kiwoong Kim | 2022-18165 | Computer Science and Engineering |
| Yunseo Lee | 2024-13731 | Aerospace Engineering |

## License

The terms below apply to the third-party components used in AirBridge. The team does not grant an open-source license for its original code or content.

| Component | Source and terms |
| --- | --- |
| Unity engine and packages | The [Unity Editor and Runtime terms](https://unity.com/legal/editor-terms-of-service/software) cover the engine. URP and the Input System use the [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license). The OpenXR plugin specifies the same license for its source code and the [Unity Package Distribution License](https://unity.com/legal/licenses/unity-package-distribution-license) for the rest. The Pipeline development tool uses the [Unity Terms of Service](https://unity.com/legal/terms-of-service). |
| Flight controls and Quest controllers | We adapted [mihasm’s Unity Drone Control](Assets/_AirBridge/Drone/ThirdParty/UnityDroneControl/NOTICE.md) and the [WebXR controller models and icons](Assets/StreamingAssets/AirBridgeLicenses/RuralFlight.txt). Retain copyright and permission notices when copying or distributing these materials under the [MIT License](https://opensource.org/license/mit). |
| Trees, ground textures and some cattle models | The 0 A.D. assets by [Wildfire Games](https://www.wildfiregames.com/) and [our adaptations](Assets/StreamingAssets/AirBridgeLicenses/RuralFlight.txt) use [CC BY-SA 3.0](https://creativecommons.org/licenses/by-sa/3.0/). Credit the creator, identify changes and share adaptations under the same terms. |
| Drone, characters, buildings, medical supplies and scenery | [Models](Assets/_AirBridge/Environment/AssetPreview/ThirdParty/NOTICE.md) from Innerscene, Grab3D, Kenney and Quaternius, scenery and textures from Poly Haven, and Mint’s [Solgae cow model](Assets/StreamingAssets/AirBridgeLicenses/MountainDispatch.txt) are available under [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/). |
| Terrain and maps | We adapted [Copernicus WorldDEM-30](data/NOTICE.md#copernicus-worlddem-30) elevation data for Solgae Village. Road and building data for the Inje practice map are © OpenStreetMap contributors, [ODbL 1.0](data/NOTICE.md#openstreetmap). |
| Speech synthesis | We used [Kokoro-82M](https://huggingface.co/hexgrad/Kokoro-82M) (model license Apache 2.0) for Solgae dispatch and training, and recorded the [Inje exercises](docs/project/scenarios/README.md) with [Flite](https://github.com/festvox/flite/blob/master/COPYING) using the `slt` voice. The app ships the generated recordings. |

For the terms covering each [package version](Packages/packages-lock.json), check the installed package’s `LICENSE.md` and any `Third Party Notices.md`. For example, the OpenXR package lists separate terms for the Khronos SDK (Apache 2.0) and the Oculus OpenXR Mobile SDK (Oculus SDK License Agreement).

When redistributing the app, include both the [bundled notices](Assets/StreamingAssets/AirBridgeLicenses/) and the [terrain attribution and disclaimer](data/NOTICE.md). The APK submitted for the course includes the Copernicus attribution but omits the disclaimer, so supply it separately.

### Reuse and disclaimer

We built AirBridge for a university course. Educational use does not automatically exempt anyone from third-party license terms.

The licensing information in this README is provided for reference. We do not guarantee its accuracy or completeness. Before using, modifying or redistributing the project or any of its components, check the original terms for your intended use, including any commercial use, and how you plan to distribute the work. Obtain any necessary permissions.

AirBridge is provided as is. To the extent permitted by applicable law, you use it at your own risk.
