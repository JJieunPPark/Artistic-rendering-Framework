# Artistic Rendering<img width="1911" height="1028" alt="스크린샷 2026-12-28 155358" src="https://github.com/user-attachments/assets/dbdb46ec-b53c-43a3-b19d-3836ba9c4ca9" />

An experimental cross-engine non-photorealistic rendering (NPR) framework focused on real-time, illustration-driven 3D rendering.
Developed by **LAMPT Technologies**, a division of LAMPT Studio.

## Overview

LAMPT Artistic Rendering explores how traditional 2D illustration techniques can be translated into interactive, real-time 3D rendering
Rather than relying solely on physically based lighting, the project treats lighting, shadows, highlights, outlines, and compositing as independently controllable artistic elements.
The long-term goal is to establish a modular rendering framework that allows artists to control visual expression beyond the constraints of conventional rendering models.

## Design Philosophy

- **Artistic Control** — Prioritize artistic intention over physical accuracy.
- **Layer-based Rendering** — Treat visual elements as independently controllable layers.
- **Engine Independence** — Separate rendering algorithms from engine-specific implementations.
- **Real-time Interaction** — Bring illustration-oriented rendering into interactive applications.
- **Modularity** — Enable individual rendering components to evolve independently.

### Shared Rendering Core

- Engine-independent HLSL functions
- Separation of rendering algorithms and engine adapters
- Reusable lighting and shadow composition functions

### Unity Integration

- Universal Render Pipeline integration
- lilToon shader integration
- Artistic Lighting Editor
- Unity Package Manager support
- External embedded package validation

### Unreal Engine Integration

- HLSL Core compatibility analysis
- Material Custom Node compilation tests
- DXC / Shader Model 6 validation
- Experimental plugin implementation

Full Unreal Engine plugin integration is currently under development.

## Engine Compatibility

| Environment | Version | Status |
|---|---|---|
| Unity | 6000.6.3f1 | Validated |
| URP | 17.6.0 | Validated |
| lilToon | 2.4.1 | Validated |
| Unreal Engine | 5.9 | Experimental |

## Research Areas
- Non-photorealistic rendering
- Stylized lighting and shading
- Illustration-driven rendering
- Real-time artistic compositing
- Cross-engine shader architecture
- Technical art tools
- Interactive cinematic rendering

## Project Status

**Experimental — Active Research & Development**
The project currently provides a modular shader library and artistic rendering toolkit built on existing engine rendering pipelines.
A broader cross-engine rendering framework is the long-term development objective.

## About LAMPT Studio

LAMPT Studio explores the intersection of technology, visual arts, and sound.
- **LAMPT Technologies** — Rendering, graphics, and interactive systems
- **LAMPT Arts** — Visual development and artistic expression
- **LAMPT Sounds** — Music and sound design

Technology as a foundation for creativity.

---

**LAMPT Technologies · LAMPT Studio**

Research and development since 2026.
