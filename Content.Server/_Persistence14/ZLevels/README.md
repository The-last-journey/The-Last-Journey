# Z-Level System

This system implements z-level mechanics for the game, allowing for multi-layered environments where entities can move between different vertical levels.

## Features

- **Z-Level Management**: Create and manage multiple z-levels in the game world
- **Entity Movement**: Entities can move between z-levels with appropriate physics and visual effects
- **Hole System**: Create holes that allow entities to fall between z-levels
- **Visual Effects**: Dimming of floors on upper z-levels to create a visual distinction
- **Atmospheric Flow**: Air pressure and flow between connected z-levels through holes

## Components

### ZLevelComponent
- Defines a z-level in the game world
- Manages z-level properties like height, pressure, and atmosphere

### ZLevelEntityComponent
- Tracks an entity's position and behavior within z-levels
- Manages z-level specific movement and interaction properties

### ZLevelHoleComponent
- Defines holes in z-level grids that allow entities to fall through
- Configures target z-levels and movement behavior

### ZLevelVisualsComponent
- Manages visual effects for z-levels
- Handles dimming and other visual properties

### ZLevelAtmosphereComponent
- Manages atmospheric properties for z-levels
- Handles pressure and flow between connected z-levels

## Systems

### ZLevelSystem
- Main coordinator for all z-level functionality
- Handles creation, movement, and coordination of z-level components

### ZLevelMovementSystem
- Manages movement physics between z-levels
- Handles entity positioning and collision detection

### ZLevelVisualsSystem
- Manages visual effects for z-levels
- Implements dimming and other visual properties

### ZLevelAtmosphereSystem
- Manages atmospheric flow between z-levels
- Handles pressure differences and air flow through holes

## Usage

1. Create z-levels using the `ZLevelSystem.CreateZLevel()` method
2. Add entities to z-levels using the `ZLevelEntityComponent`
3. Create holes using the `ZLevelHoleComponent` to allow movement between levels
4. Configure visual effects using `ZLevelVisualsComponent`
5. Manage atmosphere using `ZLevelAtmosphereComponent`

## Commands

The system includes console commands for managing z-levels:
- `zlevel create <zLevel> <name>` - Create a new z-level
- `zlevel move <entityUid> <targetZLevel>` - Move an entity to a different z-level