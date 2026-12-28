# MCSR Tournament Tool  

**MCSR Tournament Tool** is a desktop application designed to streamline the management of Points of View (POVs) in OBS during **Minecraft Speedrunning** tournaments. This tool is tailored for streamers and tournament organizers, providing a wide range of features to simplify configuration and enhance gameplay monitoring.

<p align="center">
  <img src="Images/PresetMenu.png" alt="Preset menu"/>
</p>  
<p align="center"><em>Start app view as preset menu (view is WIP)</em></p>

<p align="center">
  <img src="Images/Whitelist.png" alt="Preset menu"/>
</p>  
<p align="center"><em>Whitelist menu view</em></p>

<p align="center">
  <img src="Images/ControllerMenu-Mode_Paceman.png" alt="Preset menu"/>
</p>  
<p align="center"><em>Controller menu view with controller mode for Paceman (view is WIP)</em></p>

<p align="center">
  <img src="Images/LeaderboardMenu.png" alt="Leaderboard Menu"/>
</p>  
<p align="center"><em>Leaderboard menu view with visible rules and evaluated players</em></p>

## Key Features  

- **Create and Manage Presets**  
  Easily configure different modes for the application, such as:  
  - **None** – basic mode without external data integration.  
  - **Paceman** – integration with [Paceman.gg](https://paceman.gg) to display current player paces along with splits.  
  - **Ranked** – support for private MCSR Ranked rooms with API integrations for obs and live pace display for players in the room.  

- **Whitelist Management**  
  Manage a custom list of players to include in Points of View (POVs).  

- **Dynamic OBS POV Management**  
  Effortlessly switch between player views with built-in POV management features using drag-and-drop functionality or by directly clicking on players and POVs.

- **Leaderboard**  
  Track player progress in real time with milestones, points, and custom scoring rules. Easily view best times, averages, and other performance statistics.

- **OBS configuration**  
  Configure obs scene items to specify data to display from whitelist, povs, leaderboard and current controller mode informations (currently basic funcionalities as for 0.13)

## Planned Enhancements  

- Support for displaying player statistics from MCSR Ranked and Paceman.
- Automated processes for creating and managing POVs in OBS.
- Detailed API to display additional information to OBS for viewers or more configurable scene config panel.
- Video and documentation tutorial.

## How to Get Started (Detailed tutorial in future)

1. Download the application from the [Releases](https://github.com/FaNim21/TournamentTool/releases). 
2. Configure initial settings for connection with OBS websocket.
3. Create or select the desired preset and add players to the whitelist.
4. Configure scene items in "Scene config" panel to see "Point of View" item from obs browser to be able drag player into.
5. Start your tournament!

For support or inquiries, feel free to reach out via Discord: FaNim#fanim

## Thanks to:
- Automattpl for ideas and motivation
- Hinxer for help with UI design
