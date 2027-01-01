# AnimeStylizedCinematic Architecture

## 프로젝트 목표

3D 캐릭터를 2D 일러스트처럼 표현하는
실시간 NPR 렌더링 파이프라인 개발.

물리 기반 조명 계산에만 의존하지 않고
조명 성분별 독립적인 회화적 제어를 제공한다.

## 현재 구조

Unity URP
  → lilToon
  → Artistic Lighting
  → Final Rendering

## 주요 파일

| 파일 | 역할 |
|---|---|
| Adapters/lilToon/LightingInput.hlsl | lilToon 커스텀 머티리얼 변수 선언 |
| Adapters/lilToon/Artistic.lilblock | ShaderLab 속성 및 기본값 |
| Adapters/lilToon/LightingHooks.hlsl | lilToon 훅, 속성 변환, Core 호출 |
| Adapters/Unity/URPLighting.hlsl | URP 주광 및 실시간 그림자 조회 |
| Core/LayerMasks.hlsl | 조명 마스크 계산 |
| Core/LayerBlend.hlsl | 레이어 합성 |
| Core/LayerLighting.hlsl | 수치 입력 기반 마스크, 디퓨즈·Cast 합성, 중첩 표시 |
| ArtisticHooks.hlsl | 기존 패스 삽입 진입점 및 include 순서 |
| ArtisticLightingWindow.cs | 통합 편집기 |
| ArtisticLightingInspector.cs | 머티리얼 편집 |

## 조명 레이어

- Direct Light
- Form Shadow
- Cast Shadow

각 레이어는 독립적인 마스크와
색상 제어 기능을 가진다.

## 검증 환경

- AruBaseline: 기본 렌더링 비교
- Hiyori: 캐릭터 렌더링 비교
- L0: Baseline
- L1Face: 얼굴 렌더링
- AruCastShadow: Cast Shadow 검증

## P1 Unity UPM 패키지

[LAMPT Artistic Rendering](Packages/com.lampt.artistic-rendering/README.md) 0.1.0-preview.1은 `Packages/com.lampt.artistic-rendering/`에 임베디드로 설치한다. 이하 R3·R4 경로는 패키지 루트 기준이다.

```text
Runtime/
  Core/
  Adapters/Unity/
  Adapters/lilToon/
  ArtisticHooks.hlsl
  *.lilcontainer
  lilCustomShaderDatas.lilblock
Editor/
  Artistic.L2.Editor.asmdef
  ArtisticLightingInspector.cs
  ArtisticLightingWindow.cs
  LightingEditing.cs
```

- Runtime은 셰이더만 포함하며 C# 어셈블리가 필요하지 않다. Editor 전용 asmdef는 기존 이름과 lilToon.Editor 참조를 유지한다.
- package.json은 URP 17.6.0과 lilToon 2.4.1을 요구한다. 프로젝트 manifest의 기존 Git 참조가 lilToon을 제공한다. packages-lock에는 embedded 항목이 추가된다.
- lilToon 임포터는 .lilcontainer 기준으로 속성 블록과 삽입 파일을 찾는다. 생성 코드의 HLSL include는 Packages/com.lampt.artistic-rendering/Runtime/ 경로, Core 내부는 상대 경로를 사용한다.
- 창은 활성 씬의 Renderer가 공유하는 Assets 아래 독립 LAMPT Opaque/Cutout 재질을 찾는다. Character 범위는 씬 내 모든 대상에 적용된다. 기존 이름 기반 그룹 분류는 유지한다.
- 프로젝트 전용 Assets/L2/Editor/L2Review.cs, 모델, 텍스처, 씬, 재질은 패키지 밖에 둔다. 설치 검증 범위는 Embedded이며 외부 레지스트리와 Git 패키지 설치는 검증하지 않았다.

### Core
엔진 독립적인 HLSL 수학 및 렌더링 알고리즘.

### Adapter
엔진별 조명, 그림자, 카메라 데이터 전달.

### Editor
아티스트용 파라미터 제어 및 디버그 도구.

## 설계 원칙

- 엔진 독립성
- 모듈화
- 확장성
- 실시간 성능
- 기존 렌더링과의 호환성
- 아티스트 중심의 표현 제어

## P2-2 HLSL Core 컴파일 검증

- LAMPT_UnrealTest의 `Plugins/LAMPTArtisticRendering`에 Runtime 모듈(PostConfigInit)과 가드가 있는 `Shaders/LAMPT.ush`를 둔다. Custom 노드가 참조하는 `/Project/LAMPT`를 플러그인 Shaders에 매핑한다. 이 경로는 내장 /Project 매핑으로도 동일 에셋을 격리 시험할 수 있도록 선택했다.
- 개발 시 에디터와 Cook 프로세스에 `LAMPT_CORE_DIR`을 Unity의 `Packages/com.lampt.artistic-rendering/Runtime/Core` 절대 경로로 전달한다. 모듈은 이를 `/ThirdParty/LAMPTCore`에 매핑한다. 래퍼는 LayerLighting.hlsl 하나만 포함하고 하위 두 파일은 원본 상대 경로로 해석한다.
- 소스 배포 시 동일 리비전의 세 .hlsl을 빌드 단계에서 플러그인 `ThirdParty/LAMPTCore`에 포함하고 해시와 배포 목록을 확인한다. 환경변수가 없을 때만 이 경로를 쓴다. 별도 편집본은 두지 않는다. Cook된 게임은 런타임 소스 매핑을 생략한다. 배포 패키지 검증은 P2-7로 남긴다.

### 고정 입력 시험

`/Game/LAMPT/M_LAMPT_CoreCheck`는 Unlit의 Emissive에 Custom Float3를 연결한다. Include File Paths는 `/Project/LAMPT/LAMPT.ush`다. 9개 함수를 직접 호출하고 하위 함수로 재계산한 diffuse와 mask의 절대 오차를 결과에 더한다.

- N=(0,0,1), L=(1,0,0), threshold=0, softness=0.25 → Direct=0, Form=0.5. 백색광, albedo=(0.25,0.5,0.75), Direct/Form 강도 1/0.5, 곱셈 모드와 불투명도 1 → diffuse=0.75×albedo.
- 합성 시험용 visibility=0.5, threshold=0.5, softness=0.25, fade=0.5 → coverage=0.5, mask=0.25. Direct 설정 재사용 시 합성색=0.8125×albedo, overlap preview=0.125. 예상 RGB=(0.328125, 0.53125, 0.734375).
- 임시 프로젝트에서 원본 include만 펼쳐 같은 가상 경로에 둔 .ush로 시험했다. UE 내장 DXC(ps_6_6, HLSL 2021)의 동일 노드 코드 DXIL 출력 상수는 예상값과 일치했다. GPU 픽셀 판독과 Unity 실행 비교는 미검증이다.
- 격리 프로젝트 UE 5.9.0 DX12 SM6 에디터 재컴파일 통과(오류·경고 0). Windows Cook은 Entry 맵과 /Game/LAMPT 포함 조건에서 성공했다. SM5·SM6 ShaderAssetInfo 양쪽에 테스트 에셋을 확인했다. 오류 0건, 호스트 이름 조회 경고 2건이다.
- LAMPT_UnrealTest에서 UBT가 Windows SDK 10.0.22621.0을 찾지 못해 C++ 컴파일 전에 중단됐다. 프로젝트 실행을 위해 .uproject의 모듈 플러그인은 비활성 상태다. 이 상태에서는 테스트 노드의 include가 해석되지 않는다. Win64 C++ 도구와 SDK 준비 후 LAMPT_CORE_DIR 설정, 플러그인 활성화, 에디터 빌드, 외부 매핑과 상대 include 확인, 해당 머티리얼을 명시한 Windows Cook 순으로 검증해야 한다. 이 통합 경로는 미검증이다.

## P2-1 Unreal Engine 5.9 호환성 분석

LAMPT_UnrealTest의 .uproject는 5.9이며 설치 엔진은 5.9.0(CL 61469031)이다. DefaultEngine.ini는 DX12, VSM 활성화, 정적 조명 비활성화를 지정한다. Substrate 값은 중복되어 실제 적용값은 미확인이다. 아래는 데스크톱 Deferred 불투명 표면을 가정한 정적 분석이다. 프로젝트에 모듈이나 머티리얼을 추가하지 않았다.

### Core 공유와 Custom 노드

- UPM의 `Packages/com.lampt.artistic-rendering/Runtime/Core`를 단일 원본으로 유지한다. 세 파일의 함수 9개와 ArtLayerParams는 기본 HLSL 타입·내장 함수만 사용한다. LayerLighting.hlsl이 나머지 두 파일을 상대 경로로 포함한다. Unity 진입점과 엔진별 Adapter는 공유 대상에서 제외한다.
- 제안 구조는 프로젝트 플러그인 LAMPT의 Runtime 모듈(PostConfigInit)과 `Shaders/Private/LAMPT.ush`다. StartupModule에서 Projects의 IPluginManager로 플러그인 위치를 구하고 RenderCore의 AddShaderSourceDirectoryMapping으로 `/Plugin/LAMPT` → Shaders를 등록한다. 기존 매핑과 충돌하지 않도록 확인한다. 현재 .uproject에 프로젝트 C++ 모듈은 없으며 소스 플러그인은 별도 빌드가 필요하다.
- UE 5.9의 `RenderCore/Private/ShaderCore.cpp`에서 CheckVirtualShaderFilePath는 일반 경로에 .ush/.usf만 허용하며 `/ThirdParty/` 아래는 확장자 제한을 면제한다. 따라서 별도 가상 루트 `/ThirdParty/LAMPTCore`를 설정으로 받은 실제 Core 디렉터리에 매핑하고, 위 .ush에서 `#include "/ThirdParty/LAMPTCore/LayerLighting.hlsl"`을 한 번만 수행하는 방안을 우선 검증한다. Core 자체에 중복 포함 방지가 없어 래퍼에 가드를 둔다.
- 에디터와 Cook 머신 모두 같은 버전의 원본 경로가 필요하다. 외부 경로 사용이 어려우면 빌드 전에 동일 리비전에서 .ush 사본 세 개를 생성하고 상대 include 확장자만 변환한다. 사본은 직접 편집하지 않고 원본 해시로 동기화를 검사한다. Cook 완료 후 런타임 매핑에 의존하지 않는다.
- [Custom 노드](https://dev.epicgames.com/documentation/en-us/unreal-engine/custom-material-expressions-in-unreal-engine)의 Include File Paths에 `/Plugin/LAMPT/Private/LAMPT.ush`를 지정한다. HLSLMaterialTranslator.cpp는 함수 정의 전에 include를 삽입하며 MaterialExpressionsToMIR.cpp도 include 목록을 전달한다. Code에는 호출문만 둔다. 예를 들어 Float2 출력에 `return ArtSurfaceMasks(N, L, Threshold, Softness);`를 사용한다. 합성용 구조체는 래퍼에서 핀 값으로 구성한다. 실제 노드 컴파일과 Cook은 미검증이다.

### 레이어별 데이터와 엔진 수정 없는 범위

| 대상 | Unreal Adapter 입력과 한계 |
|---|---|
| Direct / Form | PixelNormalWS와 선택한 Directional Light의 단위 방향(광선 진행 방향의 반대)을 같은 월드 공간에서 전달한다. Blueprint 또는 C++에서 방향과 선형 RGB·강도를 Material Parameter Collection으로 갱신한다. Core는 N만 정규화한다. ArtSurfaceMasks의 x는 Direct, y는 Form이며 둘 다 차폐 전 값이다. 광도 단위와 노출에 맞춘 key RGB 변환은 별도 검증한다. |
| 색 합성 | 텍스처 albedo와 명시적 original, 레이어 설정을 ArtDiffuseColor에 전달한다. Unlit → Emissive로 결과를 확인할 수 있다. 첫 시험은 original에 albedo를 사용한다. Deferred Base Pass에서 최종 조명색을 읽을 수 없어 레이어를 끄거나 부분 적용할 때 lilToon 원색 복원과 차이가 난다. Lit의 Base Color로 보내면 엔진 조명이 다시 적용된다. |
| Cast | 광원별 필터링된 visibility(1은 완전 노출), 거리 fade(1은 효과 제거)를 ArtCastCoverage에 전달한다. ArtCastColor는 enabled를 검사하지 않으므로 꺼짐·미지원 시 Adapter에서 합성을 건너뛴다. 시험용 마스크 텍스처로 합성만 검증할 수 있다. |
| 실제 차폐 | `DeferredLightPixelShaders.usf`의 GetLightAttenuationFromShadow는 조명 패스에서 VSM 마스크 또는 화면 감쇠를 읽는다. 일반 표면 Custom 노드에는 이 리소스와 주광원별 가시도가 제공되지 않는다. VSM 활성화나 디렉터리 매핑만으로 접근할 수 없다. |

엔진 수정 없이 동적 Cast가 필요하면 별도 광원 시점 깊이 Render Target과 월드 위치의 광원 공간 투영으로 자체 가시도를 구하는 방안을 검토한다. 추가 렌더 비용, 깊이 기준, bias, 필터링과 범위 밖 처리가 필요하며 엔진 VSM과 일치하지 않는다. 기존 VSM 재사용이나 기본 조명 단계 교체는 별도 렌더러 연동 검토가 필요하다.

다음 검증은 고정 N·L과 임계값으로 Unity 마스크 대조 → 복수 노드 중복 포함 및 하위 파일 변경 시 재컴파일 확인 → DX12 Cook → 실제 광원 연결 순으로 진행한다. Cast는 0/1 가시도와 fade 경계부터 독립 검증한다.

## R4 Unity / URP / lilToon Adapter

`Runtime/ArtisticHooks.hlsl`은 Core → URP 조회 함수 → lilToon 훅 순으로 파일을 포함한다. 호출 방향은 lilToon 훅에서 URP와 Core로만 향한다. URP 조회 함수는 Core나 lilToon을 호출하지 않고 Core는 자체 상대 경로만 포함한다.

- **Unity / URP** — ArtMainLightDirection과 ArtMainLightColor는 월드 방향과 RGB를 각각 float3로 반환한다. ArtReadMainShadow(positionWS, out visibility, out fade)는 그림자 지원 여부를 반환한다. 미지원 시 훅에서 즉시 0을 반환해 가시도 재매핑을 건너뛴다.
- **lilToon** — LightingHooks가 fd, 뷰 선택, 조기 반환, ArtLayerParams 구성을 담당한다. BEFORE_SHADOW에서 감쇠를 저장하고 BEFORE_RIMSHADE에서 복원 후 합성한다. BEFORE_OUTPUT은 디버그 RGB만 기록한다. Core 호출별 입출력은 아래 R3 표와 같다.
- **셰이더 생성** — 기존 .lilcontainer 4개와 lilCustomShaderDatas.lilblock은 셰이더 루트에 유지한다. 컨테이너의 lilProperties는 Adapters/lilToon/Artistic.lilblock을 읽는다. PassOpaque와 PassCutout은 같은 폴더의 LightingInput.hlsl로 LIL_CUSTOM_PROPERTIES를 선언한 뒤 기존 ArtisticHooks.hlsl을 삽입한다. 셰이더 이름, GUID, Inspector 및 속성 계약은 유지한다.

## R3 엔진 독립 HLSL Core

R3 당시 ArtisticHooks.hlsl에 있던 엔진 연동은 R4에서 위 두 Adapter로 이동했다.

`Runtime/Core/LayerLighting.hlsl`은 상대 경로로 LayerMasks와 LayerBlend만 포함한다. 기존 네 함수는 그대로 사용한다. ArtLayerParams는 tint(float3), intensity, influence, blend, enabled, opacity(각 float)를 전달하는 지역 구조체다. 머티리얼 선언과 에디터 속성명은 유지한다.

| Hooks 호출자 | Core 함수 | 수치 입력 → 출력 |
|---|---|---|
| ArtMasksWS | ArtSurfaceMasks | 같은 공간의 노멀·광원 방향, threshold, softness → 노멀 정규화 후 내적으로 계산한 Direct/Form |
| ArtDiffuse | ArtDiffuseColor | original, albedo, 광원 RGB, 마스크 쌍, Direct/Form 설정 → albedo 기반 합성 후 최대 불투명도로 원색과 보간한 RGB |
| ArtCastMask | ArtCastCoverage | 가시도, threshold, softness, fade → CastCoverage 결과 × (1 − fade). 그림자 미지원 시 Hooks에서 0 반환 |
| ArtComposite | ArtCastColor | 디퓨즈 결과, albedo, Cast 마스크, 광원 RGB, Cast 설정 → 마스크 × 불투명도로 Cast 색과 보간한 RGB |
| ArtDebug | ArtCastPreview | Cast, Form, 중첩 여부 → Cast 또는 Cast × Form 회색 RGB |

## R2 엔진 의존성 분석

R3 분리 이전의 분석 기록이다. Unity 6000.6.3f1 / URP 17.6.0 기준이며 경로는 `Assets/L2/` 기준이다. 함수가 없는 선언 파일은 매크로나 지시문을 기재했다. C#의 void 함수는 관찰 가능한 변경을 출력으로 표기한다.

### 1. 엔진 독립 HLSL — 그대로 재사용

| 경로 | 함수 | 입력 → 출력 | 외부 의존성 |
|---|---|---|---|
| Shaders/Core/LayerMasks.hlsl | ArtisticMasks | N·L, Form threshold, softness → float2(Direct, Form) | HLSL max, smoothstep, saturate |
| Shaders/Core/LayerMasks.hlsl | CastCoverage | 필터링된 가시도(1이면 빛이 통과), threshold, softness → float 가림률 | HLSL min, max, smoothstep, saturate |
| Shaders/Core/LayerBlend.hlsl | PaintLayer | albedo, tint, intensity, lightRGB, influence, mode → float3 레이어 색 | HLSL lerp, 산술 및 분기 |
| Shaders/Core/LayerBlend.hlsl | ComposeLayers | original, direct, form RGB와 float2 coverage → float3 합성색 | HLSL saturate, 산술. Form이 Direct 가중치를 줄임 |

네 함수는 전역 머티리얼 값이나 텍스처를 읽지 않는다. 현재 ComposeLayers의 original 인수에는 albedo가 들어간다. lilToon 원색으로 복귀하는 보간은 호출자인 ArtDiffuse가 담당한다.

### 2. Unity / URP — 호스트에 유지

URP 광원·그림자 조회는 현재 4절의 함수 안에 있다. C# 편집 코드는 URP 그림자 맵을 직접 읽지 않는다.

| 경로 | 함수 | 입력 → 출력 또는 효과 | 외부 의존성 |
|---|---|---|---|
| Editor/ArtisticLightingWindow.cs | Open, OnEnable, OnDisable, PlayState | 메뉴·창 생명주기·재생 상태 → 창 표시, 이벤트 등록·해제, 프리셋 로드 및 갱신 | EditorWindow, EditorApplication, Undo, EditorPrefs, JsonUtility |
| Editor/ArtisticLightingWindow.cs | Refresh, GroupOf, SelectScope | 활성 씬, 공유 재질 이름, 선택 범위 → 광원, 그룹명, 대상 Material 배열 | SceneManager, RenderSettings.sun, AssetDatabase, AruLighting/AruCastShadow 경로, Assets/L2/Materials/ 및 _ArtView |
| Editor/ArtisticLightingWindow.cs | OnGUI, Layer, DrawProperty, Palette | 대상, 필드명, 펼침 상태, GUI 입력 → 값 표시, 편집 요청, 색상 기록 조회, 프리셋 저장 | IMGUI, Shader 속성 메타데이터, LightingPalette, LightingPreset |
| Editor/ArtisticLightingWindow.cs | Edit, ResetFields, Recall | 필드와 Color(스칼라 포함), 기본값 또는 프리셋 → 선택 재질 값 변경 | Material, Shader, Undo, EditorUtility, LightingGesture |
| Editor/ArtisticLightingWindow.cs | DrawLight, 로컬 Change | 광원 UI, 대상 객체와 변경 동작 → 활성 상태·회전·색·강도 변경, 씬 변경 표시 | Light, Transform, EditorSceneManager, LightingGesture |
| Editor/ArtisticLightingWindow.cs | Update, Finish, AfterUndo, Sync, OnInspectorUpdate | 입력 종료·Undo·갱신 이벤트 → 제스처 종료 및 뷰 갱신 | UnityEditor.ColorPicker 리플렉션, EditorApplication, InternalEditorUtility, Repaint |
| Editor/LightingEditing.cs | LightingPalette.Key, Read, Remember | 속성명과 이전 HDR 색 → 설정 키, 팔레트 조회·저장 | Application.dataPath, Color, EditorPrefs, JsonUtility |
| Editor/LightingEditing.cs | LightingGesture.Begin, Finish | 속성명, Object 배열, 선택적 기록, remember → Undo 그룹 및 이전 색 기록 | Undo, Material, Color, LightingPalette |
| Editor/LightingEditing.cs | LightingPreset.Capture, 로컬 Read | Material 배열과 속성 목록 → 공통 값만 담은 프리셋 | Material.GetColor/GetFloat, Color, LINQ |
| Editor/L2Review.cs | Body, Open | 현재 씬 또는 고정 씬 경로 → 29슬롯 렌더러 검색 또는 AruLighting 열기·Face 선택 | Object.FindObjectsByType, SkinnedMeshRenderer, EditorSceneManager, Selection, AssetDatabase |
| Editor/L2Review.cs | Run, 로컬 Set·Tint, Capture | AruBaseline/AruLighting, 임시 재질, 속성값, 캡처명 → 매핑·셰이더 검사, 로그, 선택적 PhaseL2/Review/*.png | RenderSettings.sun, ShaderUtil, Full 카메라, RenderTexture, Texture2D, 파일 I/O. AruCastShadow 전용 검증은 아님 |

### 3. lilToon 확장 계약 — lilToon Adapter에 유지

| 경로 | 매크로·지시문 | 입력 → 출력 | 외부 의존성 |
|---|---|---|---|
| Shaders/LightingInput.hlsl | LIL_CUSTOM_PROPERTIES | _ArtView, _Direct*, _Form*, _Cast* → float 및 float4 전역 변수 선언 | lilToon 속성 삽입 규약. 광원 조회 기능 없음 |
| Shaders/lilCustomShaderDatas.lilblock | ShaderName, EditorName | Artistic/L2와 ArtisticLightingInspector → 생성기 이름 설정 | lilToon 커스텀 셰이더 생성기 |
| Shaders/ArtisticHooks.hlsl | BEFORE_SHADOW | fd.attenuation, 뷰, Cast 활성·불투명도 → 감쇠 저장, 최종 합성에서 Cast 사용 시 1로 임시 치환 | lilToon fd와 훅 실행 순서, 커스텀 전역값 |

### 4. 혼합 의존성 — 계산과 연결 지점 구분

아래 HLSL 함수는 모두 `Shaders/ArtisticHooks.hlsl`에 있다. WS는 월드 공간이다.

| 함수·훅 | 입력 → 출력 | 현재 의존성 및 분리 경계 |
|---|---|---|
| ArtMasksWS | normalWS → float2 Direct/Form | URP GetMainLight().direction과 _Form 설정은 Adapter 입력. normalize, dot, ArtisticMasks 호출은 Core 후보 |
| ArtDiffuse | original, albedo, normalWS → float3 디퓨즈 | GetMainLight().color, ArtMasksWS, _ArtView와 Direct/Form 전역값. PaintLayer, ComposeLayers, 불투명도 정규화 및 원색 보간은 Core 후보 |
| ArtCastMask | positionWS → float Cast | URP MAIN_LIGHT_CALCULATE_SHADOWS, TransformWorldToShadowCoord, MainLightRealtimeShadow, GetMainLightShadowFade는 Adapter. CastCoverage와 거리 감쇠 곱은 수치 연산. 미지원 분기는 0 |
| ArtComposite | original, albedo, normalWS, positionWS → float3 합성색 | ArtDiffuse, ArtCastMask, GetMainLight().color, _Cast* 및 _ArtView. albedo 기반 PaintLayer와 마지막 lerp는 Core 후보 |
| ArtDebug | color, normalWS, positionWS → float3 원색 또는 회색 마스크 | _ArtView, ArtMasksWS, ArtCastMask. 마스크 선택·중첩 곱은 순수 계산 가능. 뷰 번호 매핑은 호스트 계약 |
| BEFORE_RIMSHADE, BEFORE_OUTPUT | 저장한 감쇠 및 fd.col.rgb, fd.albedo, fd.N, fd.positionWS → 감쇠 복원, 합성 및 디버그 RGB 기록 | lilToon fd와 실행 시점, ArtComposite·ArtDebug를 통한 URP 간접 의존. 훅은 Adapter에 유지 |

| 경로 | 함수·지시문 | 입력 → 출력 | 외부 의존성 |
|---|---|---|---|
| Shaders/Artistic.lilblock | _ArtView, _Direct*, _Form*, _Cast* | 이름·타입·범위·기본값 → 머티리얼 속성 | Unity ShaderLab 속성 및 lilProperties 삽입, C# 필드명과 일치 필요 |
| Shaders/Opaque.lilcontainer, Shaders/Cutout.lilcontainer | lilProperties, lilPassShaderName, lilSubShaderURP, CustomEditor | 기본·추가 속성과 숨김 패스명 → 공개 셰이더 및 Inspector 연결 | lilToon DefaultUsePass, URP, ShaderLab 큐·태그 |
| Shaders/PassOpaque.lilcontainer, Shaders/PassCutout.lilcontainer | LIL_RENDER, HLSLINCLUDE, lilSubShaderInsert, lilSubShaderURP | Opaque 0 또는 Cutout 1, LightingInput과 ArtisticHooks → 숨김 URP 패스 | lilToon Default, Unity 프로젝트 include 경로, URP |
| Editor/ArtisticLightingInspector.cs | OnGUI, 로컬 Draw·Layer | MaterialEditor, MaterialProperty 배열, 속성명·접힘 상태 → L2 속성 편집 및 원본 UI 표시 | Unity ShaderGUI, MaterialEditor.ShaderProperty, lilToon.lilToonInspector.OnGUI |

### 분리 순서와 보존 조건

1. **R3 Core** — 기존 네 함수를 기준으로 계산부에 필요한 수치 입력을 명시한다. 표면 RGB와 albedo, 동일 공간의 노멀·광원 방향, 광원 RGB, 그림자 지원 여부·가시도·거리 페이드, 레이어별 설정을 구분한다. 출력은 Direct/Form/Cast 마스크와 합성 RGB다. Core는 fd, Light, 전역 속성명, Unity 경로를 참조하지 않는다.
2. **R4 URP Adapter** — 광원 방향·색 및 월드 위치 기반 그림자 조회를 담당한다. 필터링과 Bias는 엔진에 남기고, 필터링된 가시도에 CastCoverage를 적용한 뒤 (1 − fade)를 곱한다. 현재의 조기 반환을 유지해 불필요한 그림자 샘플링을 피한다.
3. **R4 lilToon Adapter** — 머티리얼 설정과 fd를 수치 입력으로 변환한다. BEFORE_SHADOW → BEFORE_RIMSHADE → BEFORE_OUTPUT 순서와 감쇠 복원을 유지한다. RGB만 기록하고 알파·컷아웃·패스 구성은 기존 경로에 맡긴다. Unity 편집기와 검증 도구는 Core 밖에 둔다.
4. **회귀 확인 계획** — 비활성·원본 경로, Direct/Form 가중치, Cast 후합성, 그림자 미지원, 디버그 0~5를 비교한다. 중첩 디버그는 Form × Cast이며 최종색은 Direct/Form 결과에서 Cast 색으로 Cast 마스크 × 불투명도만큼 보간한다. 두 연산을 구분한다.

R2는 현행 소스 분석과 계획만 포함한다. 위 분리 및 회귀 검증은 후속 단계에서 수행한다.
