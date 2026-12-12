# KinematicsDemo + MCP Server - With MAUI Client
Demo of a **WPF** app showing articulated jointed segments in a kinematic chain.
The robot is controlled by an AI of your choice over **MCP** using tool calling 
## The robot we are trying to simulate is a scara robot like the Brooks PF400 (TM) robot
The robot has 3 joints. The first joint is fixed to the origin*, the second joint is fixed to the end of the first segment 
and the third joint is fixed to the second segment. The end effector is the point of grasp
The robot can move on the Z AXis by moving up and down a mast, whilst moving the 2d plan the Arm can operate. (Same with the X or Y axis) if the robot is capable of moving on rails.


![image](KinematicsDemo/ReadMeImages/KinematicsSampleMain.png)

## Solution structure
* **WPF** Application for the Robot UI and MCP Server
* **MAUI** Application for the mobile client to connect to the MCP server and control the robot remotely.

### The MAUI app connects to the MCP server which connect to local or remote AI which in turn sends commands to the robot. 

### The MAUI app also receives the robot state from the MCP server and updates the UI accordingly.

![image](KinematicsDemo/ReadMeImages/MCPClient.png)

## Build requirements
* .NET 11 SDK with the .NET MAUI 11 workloads
* Windows for the WPF application and Windows MAUI target; a Mac with Xcode for Apple platform packaging
* Android 7.0 (API 24) or later for the Android client

Build the solution with `dotnet build KinematicsDemo.slnx`.
Run the tests with `dotnet test KinematicsDemoTests/KinematicsDemoTests.csproj`.

## Robot rendering and playback improvements

### More efficient 3D rendering

The perspective robot view reuses SkiaSharp paints, fonts, typefaces, and its face-path builder. Temporary geometry uses stack storage, each vertex is projected once per solid, and only visible faces are sorted for drawing. The window also skips the legacy 2D drawing that the 3D view immediately cleared. Rendering resources are disposed and refresh events are disconnected when the window closes.

In a local Release-mode benchmark at 1280 × 900 with 100 recorded points, managed allocations fell by approximately **79% per frame**. Rendering time remained around **0.6 ms per frame**, so a visible FPS improvement has not been established. Before-and-after comparisons produced pixel-identical output in 36 cases covering poses, grip states, lens settings, and viewport sizes; DPI-aware target picking also matched. These rendering changes preserve the existing kinematics calculations.

### Adjustable playback speed

- Use the **Playback speed** slider below **Play Recording** to select **0.25×–4×**, in 0.25× increments. The default is **1×**, and speed can change while playback is running.
- Playback follows elapsed time and requests display updates approximately every **16 ms**. Slow speeds interpolate between calculated poses; higher speeds or delayed callbacks can skip intermediate display frames while sampling the same calculated path.
- Path generation retains target spacing of at most **1 mm** for Cartesian moves and subdivisions of at most **0.5° per joint** and **1 mm of rail or mast travel**. These are calculation increments, not limits on movement between displayed frames at higher playback speeds. At 1×, each calculated step represents 16 ms of playback time.
- With **Move joints** unchecked and no recorded joint locks, playback uses sequential inverse-kinematics solves to follow straight segments between recorded targets. With **Move joints** checked, or recorded joint locks present, it interpolates joint poses. Joint interpolation takes the shortest angular route across the ±180° boundary.
- The solved recording path is cached. Changing speed or the live starting pose does not repeat its inverse-kinematics calculations; the approach from the current pose to the first recorded point is generated separately. Recording edits, movement-mode changes, precision changes, or replacement arm segments invalidate the cache.
- **Stop playback** cancels playback at the current sampled pose without applying the final pose.

The speed slider has the accessible name **Playback speed** for screen readers. The control panel scrolls to keep its controls accessible in shorter windows.

### Recorded paths stay at their defined positions

The orange recorded path uses each point's saved mast height and rail position instead of the live arm plane. Raising or lowering the arm no longer moves previously recorded points. Points defined at different heights retain their individual planes, and rail movement also preserves their recorded world positions.

### Regression coverage

The latest validation passed **111 tests**. Playback tests use a controllable clock to synchronize clock advances with observed poses, including delayed callbacks and cancellation at a known non-final pose. At **0.25×, 1×, and 4×**, regression tests verify intermediate joint ranges, continuity, traversal of every Cartesian edge, and final poses. Additional tests cover live speed changes, cache reuse and invalidation, angle wraparound, empty recordings, and rendering recorded paths after mast and rail movement.

## Technologies used
* **WPF** for the UI
* SkiaSharp for the perspective robot view and kinematics graphics
* **The MCP server is started at the begining of the WPF app**
* MAUI for the mobile client
* **Microsoft Agent Framework** in the MAUI client, using the official MCP .NET client over Streamable HTTP to expose robot commands to an OpenAI-compatible model



## Start with simple kinematic chain
in this example we will simulate a scara robot with 3 joints. 
The first joint is fixed to the origin, the second joint is fixed to the first joint and the third joint is fixed to the second joint. The end effector is fixed to the third joint. The joints are drawn
## have the arm follow the mouse pointer (on click) and stretch as close as possible to the target point
The arm will stretch as close as possible to the point where the mouse pointer is. 
The image below illustrates the earlier 2D kinematics view, which showed intermediate solver iterations. The current perspective view renders the resulting robot pose without drawing that hidden 2D overlay.
![image](KinematicsDemo/ReadMeImages/KinematicsIterations.png)
## Add independent Joint controllers each joint has a + and - button to increase or decrease the angle of the joint
Simple add a slider to the joints and bind the value to the angle of the joint. The slider is added to the joint and the joint is added to the kinematic chain. The kinematic chain is added to the view model. The view model is added to the view. The view is added to the window. The window is shown.
## Record a series of points the effector will have to follow
The angles of each joint of the robot are recorded as as well as the points and the state of the robot.
( before only the points were recorded in a file. The file is read and the points are plotted.) The points are plotted in a canvas. The canvas is added to the window. The window is shown.
## Play the recorded points and have the arm follow the points while making sure the arm add intermediate points in between based on the distance.
![image](KinematicsDemo/ReadMeImages/AnimatedSample.gif)
Playback calculates intermediate poses from travel distance and joint-angle changes, then samples them using elapsed time and the selected speed. It supports both Cartesian path following through inverse kinematics and joint-angle interpolation through **Move joints**, as described above.
## The user can lock joints to an angle
each Robot joint can be locked to an angle. The angle is set by the user. The user can lock the joint to an angle by clicking on the button. The joint will be locked to the angle closest to the current angle of the joint. 
The user can unlock the joint by clicking on the button again.
## A teach pendant was added to control the end effector position
The teach pendant is a simple UI that allows the user to control the end effector position. The user can move the end effector on the X and Y axis. The user can also move the end effector on the X,Y,and Z axis
The teach pendant UI also allows the user to record the position. The user can also play the recorded positions, And move the robot on the rail X axis

## The window now contains a small indicator at the bottom to show the position of the robot on the Z axis

# Future work
1. Add the ability to lock the effector endpoint to a point in space
2. Add the ability to lock or move individual joints without affecting the others.
3. fix glitches in the UI related to the Kinematic chain not always reproducing the recorded points correctly
4. Add Robot configurations for different configurations (rail, height, etc..) passed as parameters
5. Add a service to control the robot over a mobile device 

# Using Local AI
Here is an inference parameters example for a local AI model that can be used to control the robot over MCP. The model is a simple feedforward neural network that takes as input the current state of the robot and the target point and outputs the angles of the joints to reach the target point. The model is trained on a dataset of random points in space and the corresponding joint angles to reach those points. The model is then used to control the robot in real-time over MCP.
## Inference parameters using:  LM Studio -- qwen3.8-27b
![image](KinematicsDemo/ReadMeImages/Qwen38Params.png)

