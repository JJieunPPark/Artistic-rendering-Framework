# L2 Lighting 설계와 구현 순서

## 기준 및 관찰

feature-core의 f8581d3은 아루 파일 98개를 추가한 기준점이다. Unity 6000.1.8f1, URP 17.1.0, lilToon 2.4.1. AruBaseline과 L0, L1Face는 비교용으로 고정한다. 모든 실험은 별도 씬, 별도 머티리얼과 필요한 경우 별도 임포트 사본에 한정한다.

현재 Assets에는 프로젝트 자체 shader/hlsl 파일이 없다. PC_Renderer는 Forward+이며 PC_RPAsset은 Depth 요청, MSAA 1이다. AruBaseline의 흰 방향광은 Shadows None이고 아루 29개 재질은 UseShadow=1이다. Face의 ShadowReceive=0이다. 기존 회전 이미지는 광원에 따른 표면 음영 검증 자료다. 투영 그림자 판정에는 가림체를 움직이는 독립 실험이 필요하다.

| 읽은 코드 | L2에서 활용할 경계 |
|---|---|
| 이전 연구 프로젝트 Assets/Stylized/StylizedLit.shader 및 StylizedLitInput.hlsl | ForwardLit, ShadowCaster, DepthOnly, DepthNormals, MotionVectors, CinematicOutlineMask의 역할을 분리한다. 알파 컷과 정점 변형은 각 패스에서 일치시킨다. |
| StylizedLitPass.hlsl:270 → StylizedLighting.hlsl:1971–1984 | UniversalFragmentStylized가 UV·탄젠트·헤어 데이터를 받고 고정/동적 그림자 강도와 틴트를 합친다. 기존 결과색에서 마스크를 역산하지 않고 입력 단계에서 각각 노출한다. |
| CinematicShadowMath.hlsl, CinematicOutlineDepth.hlsl | NprShadowRemap과 NprShadowOverlap의 범위·중첩 규칙을 검증 기준으로 사용한다. 외곽선용 깊이 판정은 조명과 독립시킨다. |
| Packages/jp.lilxyzw.liltoon/Shader/Includes/lil_pass_forward_normal.hlsl:447–471, 521–542, 606 | BEFORE_SHADOW와 OVERRIDE_SHADOW 양쪽 분기, BEFORE_REFLECTION, BEFORE_RIMLIGHT와 OVERRIDE_RIMLIGHT, BEFORE_OUTPUT 순으로 확인한다. 마스크가 필요한 시점에만 개입한다. |
| lil_common_frag.hlsl의 lilGetShading, lil_common_macro.hlsl의 lilGetAdditionalLights | 얼굴 SDF·그림자 경계·광원 집계를 우선 활용한다. 집계된 광원색으로 개별 광원이나 shadowAttenuation을 복원할 수 없다. 독립 키라이트가 필요할 때만 URP 주광을 별도로 취득한다. |

## 마스크와 색의 계약

먼저 단일 forward 패스 안에서 처리한다. 각 레이어는 개념적으로 독립적이며 텍스처 열 장을 생성하지 않는다. 입력은 동일한 프레임의 원본 albedo, 월드 N/V/L, UV, 선택적 T와 부호, 광원색과 거리 감쇠, 실시간 가시성, 재질별 허용 정보다. 마스크 단계에서는 이전 레이어의 출력 RGB를 읽지 않는다.

| 요소 | 원시 마스크와 출처 | 합성 의미 |
|---|---|---|
| Direct Light | 실제 주광 N·L의 양수부와 거리 감쇠 | 광원색을 반영한 밝은 면의 목표색. Form과 Cast 적용 전 계산 |
| Form Shadow | 실제 광원 방향과 법선의 내적을 반전해 경계화. 얼굴은 승인된 SDF 또는 완만한 별도 규칙 | 형태에 의한 어두운 면. Direct의 램버트 감쇠와 중복되지 않도록 툰 모드에서 Direct는 평탄한 밝은 면 사용 |
| Cast Shadow | 실제 주광 1−shadowAttenuation. 수신 꺼짐, 그림자 맵 부재 시 0 | 가림체에 의한 영역. Form과 별도 색 및 강도 |
| Deep Shadow | 아티스트 마스크 또는 Form×Cast 교집합 | 선택적으로 가장 깊은 지점만 추가 착색 |
| Ambient Occlusion | 1−가시성. 기존 연구 AO는 G 채널, 흰색이 중립 | 간접광에만 적용. URP SSAO 중복 적용 방지 |
| Specular | 실제 광원의 N·H와 거칠기, 가시성 | 금속·광택 재질의 선택적 가산 |
| Anisotropic Specular | T/B·H와 방향 맵, 가시성 | 머리카락 등의 방향성 반사. 유효한 기저가 없으면 0 |
| Rim Light | 1−N·V 기반 가장자리와 선택적 광원 방향 게이트 | 실제광 추종 또는 가상 림 중 선택 |
| Fill Light | 가상 방향과 N의 내적 또는 그린 마스크 | 어두운 면의 밝기 보완. 실제 추가광과 별도 |
| Bounce Light | 가상 반사 방향, 하향 법선과 영역 마스크 | 국소 간접색. 실제 GI와 독립적으로 조정 |

각 요소에 Enabled, Color, Intensity, Threshold, Softness, Mask Texture와 채널·UV, Brush Texture와 타일링, Blend Mode, Light Influence를 둔다. 기본값은 비활성, 빈 마스크와 브러시는 1이다. 광원 추종률 0은 아티스트 기준, 1은 실제 광원 반응이다. 가상 요소는 별도 방향과 색을 사용한다. 실제광이 없으면 실제광 전용 요소는 0이다.

1. 원시값을 0–1로 정규화하고 smoothstep(Threshold−w, Threshold+w, raw)로 경계화한다. w는 Softness와 최소 폭 중 큰 값이다. 마스크·브러시는 선형으로 읽어 곱한다. 독립 디버그 출력으로 raw와 최종 범위를 확인한다.
2. 선형 HDR에서 직접광과 간접광을 분리한다. Form과 Cast는 기본적으로 max로 합치고 교집합에서 Cast 우선, 나머지 Form 가중치는 max(Form,Cast)−Cast로 둔다. Deep은 별도 허용 시에만 적용한다. AO는 간접광에만 곱한다.
3. Fill/Bounce, 반사 두 종류, Rim 순으로 합성한다. Replace는 lerp, Multiply는 색 승수 보간, Add는 HDR 가산으로 처리한다. Intensity는 한 번만 적용한다. 투명도와 컷아웃 판정은 원본 경로를 유지한다.
4. 모든 요소가 꺼지면 원본 lilToon 경로로 통과한다. 활성 요소가 소유하는 기본 연산만 대체하며, 원본의 최종색 위에 같은 그림자나 반사를 다시 더하지 않는다. 재질 기본값과 컷별 일시적 오버라이드는 구분한다.

## 제안 파일 구조와 순서

아래 경로는 향후 생성 후보이다. 각 단계에서 동일 포즈·노출·카메라·광원으로 비활성/활성을 비교하고 승인된 단계만 다음 단계에 반영한다.

1. Assets/L2/Scenes/AruLighting.unity 및 Materials/에서 기준 복제. 공식 컨테이너 템플릿을 이용해 Shaders/Lighting.lilcontainer와 별도 선언 블록을 구성한다. 무효화 시 원본 일치, Opaque/Cutout, 깊이와 그림자 패스를 먼저 확인한다.
2. Shaders/Includes/LightingInput.hlsl, LayerMasks.hlsl, LayerBlend.hlsl로 입력·마스크·합성을 분리한다. Direct와 Form부터 단일 주광 0°/90°/180°에서 확인한다. 정면·반측면·측면·역광으로 얼굴을 따로 검토한다.
3. 복제 씬에서만 주광 그림자와 수신을 켜고 가림체 이동 전후에 Cast만 이동하는지 확인한다. 이어서 Deep, AO를 각각 추가하고 교집합과 흰 AO의 중립성을 검사한다.
4. Specular, 검증된 탄젠트 기반 이방성, Rim, Fill, Bounce를 차례로 추가한다. Editor/LightingInspector.cs는 필요한 제어가 확정되면 만든다. 키워드는 반사 등 무거운 기능군으로 제한한다.
5. Runtime/Rendering/ArtisticRendererFeature.cs, CharacterDataPass.cs, ArtisticCompositePass.cs와 Shaders/ScreenComposite.shader는 화면 후보정 단계로 미룬다.

## Render Graph와 비용

URP 17.1 UniversalRendererRenderGraph.cs의 AfterRenderingPostProcessing 호출(1591)과 FinalBlit(1646)을 기준으로 한다. 장면 투명물 및 카메라 색보정 후 최종 게임 카메라에서 한 번만 실행한다. Screen Space Overlay UI는 별도 합성하고 Camera/World Space UI는 전용 UI 카메라나 레이어로 분리한다. HDR UI, 카메라 스택, 최종 AA와 업스케일 순서는 Frame Debugger로 각각 검증한다. 이미 UI가 포함된 색 버퍼에는 적용하지 않는다.

캐릭터 전용 RendererList로 보이는 표면의 Character Mask와 Material ID를 RG8에 기록한다. R은 커버리지, G는 0을 배경으로 예약한 1–255 ID이며 점 샘플링한다. 깊이 테스트와 원본 알파 컷을 공유한다. Depth와 Normal은 URP 입력을 우선 재사용하고 필요한 경우에만 노멀 프리패스를 요청한다. 반투명·MSAA 경계의 ID 혼합은 별도 검증한다. RecordRenderGraph에서 읽기와 쓰기 핸들을 분리하고 중간 색을 다음 패스로 넘긴다. 백버퍼 직접 샘플링을 피하고 동적 해상도와 XR 크기를 descriptor에서 상속한다.

| 비용 항목 | 계획 단계 추정 |
|---|---|
| 재질 레이어 | 기본 산술은 동일 패스. 독립 마스크와 브러시는 활성 요소당 최대 2회 추가 샘플, 10개 전부 개별 사용 시 20회. UV가 같을 때 채널 패킹과 샘플 공유. 모든 on/off를 키워드로 만들면 최대 1,024조합 |
| 그림자와 데이터 | 실시간 캐스터 및 캐스케이드별 드로 비용, PCF 탭 비용이 발생한다. ID 기록은 대상 서브메시별 추가 드로가 필요하며 노멀 프리패스 비용은 별도다. |
| 1920×1080, 단일 샘플 | RG8 약 3.96 MiB, RGBA16F 임시 색 15.82 MiB. 색 읽기·쓰기와 RG8 읽기만으로 화면당 약 35.6 MiB, 60 fps에서 약 2.09 GiB/s의 논리적 전송량. 4K는 약 4배다. 압축·캐시·깊이·노멀·추가 복사는 제외했다. |

실측 시 같은 장치와 해상도에서 기본, 레이어 단독, 전체, UI 합성까지 단계별 GPU 시간 중앙값과 상위 95백분위, 드로 수, 임시 RT 최대 메모리를 비교한다.

## 부록 · Aru 탄젠트 검증

Unity 6000.1.8f1 임시 프로젝트에 FBX, PNG와 동일한 .meta를 복사했다. ModelImporter.importTangents만 Import와 CalculateMikk로 바꾸어 각각 SaveAndReimport했다. 원본 바이너리에서 LayerElementNormal과 LayerElementUV는 확인됐고 LayerElementTangent와 LayerElementBinormal은 발견되지 않았다. Import 시 Unity도 해당 채널 부재를 보고했다.

| 항목 | Import | Calculate MikkTSpace |
|---|---:|---:|
| 정점 / UV0 / 노멀 각각 | 180,993 | 191,699 |
| 탄젠트 | 0 | 191,699 |
| 삼각형 | 227,639 | 227,639 |
| 블렌드셰이프 / 슬롯 | 49 / 29 | 49 / 29 |

정점 분할로 10,706개 증가했다(+5.92%). Float32×4 탄젠트만 약 2.93 MiB이며 분할된 다른 속성 및 모프 데이터 비용은 별도다. Unity에서 B = cross(N,T.xyz) × T.w로 복원했다. B 길이 제곱 0.98–1.02 및 |N·T| < 0.001 기준을 벗어난 정점은 243개이며 그중 2개는 B 길이 제곱 > 0.00001 조건도 통과하지 못했다.

서브메시별 삼각형 세 꼭짓점의 속성 해시를 정렬해 순서와 정점 번호에 무관하게 중복 수를 포함하여 대조했다. 위치·노멀·UV0–7을 합친 비교에서 기존 삼각형 29개가 정확히 대응하지 않았다. 여기에 49개 모프 프레임의 위치·노멀 델타를 포함하면 불일치가 39,538개다. 이 수치는 정확 일치 검사이며 개별 채널의 오차 크기나 가시적 손상 수를 나타내지 않는다. 임포트된 머티리얼 이름과 텍스처 경로 순서는 두 모드에서 동일했다. 실제 AruBaseline의 29개 머티리얼 GUID와 6장 MainTex 참조도 Mapping.csv와 일치했다.

판정은 탄젠트 생성 가능, 원본과 동등성 미확인이다. 기준 설정은 Import로 유지한다. 이방성 단계 이전에 복제본에서 UV 이음새와 퇴화 삼각형을 구분하고, 모프별 위치와 노멀 오차를 허용치로 재측정한다. 얼굴 표정과 헤어 하이라이트를 동일 구도에서 확인한 뒤 채택한다.
