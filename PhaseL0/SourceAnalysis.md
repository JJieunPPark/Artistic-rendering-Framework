# Phase L0 소스 분석과 확장 판단

## 설치 기준

독립 프로젝트 AnimeStylizedCinematic의 기존 URP 템플릿을 사용했다. Unity 6000.1.8f1 / URP 17.1.0 / lilToon 2.4.1이다. 별도의 임시 프로젝트에서 같은 에디터와 URP로 패키지 임포트를 먼저 실행했다. 대상 프로젝트의 Packages/manifest.json은 공식 태그의 커밋 e698a2f791bd28dd1aabf227c74f14bedeca3587에 고정한다. 패키지는 MIT이며 Copyright (c) 2020-present lilxyzw 및 허가문을 복제물 또는 상당 부분에 동봉해야 한다. 패키지 내 LICENSE 및 Third Party Notices.md를 그대로 유지한다.

[공식 릴리스](https://github.com/lilxyzw/lilToon/releases/tag/2.4.1) · [분석 대상 소스](https://github.com/lilxyzw/lilToon/tree/2.4.1/Assets/lilToon)

## 패스와 데이터 흐름

아래 경로는 Packages/jp.lilxyzw.liltoon 기준이다.

| 위치 | 읽을 내용 |
|---|---|
| Shader/lts.shader | 기본 불투명 머티리얼의 프로퍼티와 UsePass 선언. 렌더 모드별 셰이더와 외곽선 변형은 Shader 폴더에 있다. |
| Shader/Includes/lil_common_appdata.hlsl → lil_common_vert.hlsl | 메시 입력의 위치·법선·탄젠트·UV를 읽고 패스가 요구하는 클립 좌표 및 보간값을 구성한다. 외곽선 변형은 lil_vert_outline.hlsl을 참조한다. |
| Shader/Includes/lil_pass_forward_normal.hlsl → lil_common_frag.hlsl | 보간값으로 lilFragData를 구성한다. 메인 텍스처와 색, 알파, 법선, 직접광과 그림자를 처리한 후 활성화된 반사·MatCap·Rim 등의 연산을 적용한다. 알파 전용 패스의 공통 코드는 lil_common_frag_alpha.hlsl에 있다. |
| Shader/Includes/lil_pipeline_urp.hlsl 및 lil_common_macro.hlsl | URP 조명 및 그림자 API와 공통 셰이더를 연결한다. URP용 lilGetAdditionalLights는 GetAdditionalLight와 라이트 루프를 사용하며 클러스터 경로도 분기한다. 추가광별 연출은 이번 단일광 씬의 검증 범위를 벗어난다. |
| Shader/Includes/lil_common_frag.hlsl / lilGetShading | 광원과 법선의 내적을 바탕으로 경계, 블러, 각 단계의 그림자색과 마스크를 합성한다. ShadowBorderMask RGB는 단계별 경계/AO에 쓰인다. 일반 Strength Mask는 R 강도, 얼굴 SDF 모드는 좌우 R/G, 일반 음영 혼합 B, 강도 A를 사용한다. |
| Shader/Includes/lil_common_frag.hlsl / lilGetRim, lilGetMatCap, lilGetMatCap2nd | 시선과 법선에 따른 림, 시점 기준 MatCap 샘플링과 마스크 합성을 제공한다. 이방성은 T/B 방향과 이방성 법선을 반사·MatCap 경로에 사용한다. |
| Editor/lilInspector 및 lilEditorGUI.cs | 기능별 Inspector, 렌더 상태와 프로퍼티 편집의 출발점이다. 씬 도구와 머티리얼 Inspector의 책임을 별도로 유지할 수 있다. |
| CustomShaderResources/URP, CustomShaderResources/Properties 및 BaseShaderResources | 공식 컨테이너와 블록 구성을 따라 별도 Assets 하위 커스텀 셰이더를 만드는 참조 위치다. 예를 들어 BEFORE_SHADOW 훅은 기본 그림자 처리 직전의 입력을 바꾸는 후보이며 최종 합성 순서는 forward 패스에서 확인한다. |

## 연구 기능 비교

| 분류 | 연구 항목 | 채택 판단 |
|---|---|---|
| 기본 제공 | 툰 그림자 밴드, 실시간 그림자 수신, 다중광 처리, Rim, MatCap, 이방성 반사, 팽창형 외곽선 | lilToon 구현을 사용한다. 이번 검토 씬은 기본 불투명 변형을 사용한다. |
| 설정으로 구현 | 부위별 그림자 경계·단계별 AO·얼굴 좌우 SDF·외곽선 폭 마스크·헤어 방향성 하이라이트 | 복제한 테스트 머티리얼에서 한 항목씩 비교할 수 있다. 얼굴 모드는 오브젝트 축을 사용하므로 머리 회전을 포함한 컷에서 확인해야 한다. |
| 연구 코드 재사용 후보 | Phase 1 얼굴 Shape Map·코 앵커 좌표, Phase 2 고정 AO(G)·영역(RGB)·Artist(R) 마스크와 디버그 뷰 | 기존 텍스처의 채널 계약과 좌표계는 lilToon SDF와 다르다. 좌표 전달 및 마스크 의미를 먼저 보존하고 공통 음영 계산은 기본 패스를 활용한다. |
| 별도 모듈 후보 | 고정/동적 그림자의 독립 색·경계·합성, 헤어 그림자 프록시, 브러시 선화, 실루엣과 내부선 분리 | 합성은 프로젝트 전용 커스텀 패스 훅, 프록시는 별도 렌더러, 내부선과 화면 공간 레이어는 별도 URP Renderer Feature가 검토 대상이다. |
| 별도 제작 도구 | 컷별 Timeline 제어, 시네마틱 EditorWindow, Unreal 포팅 | 각각 트랙/클립, 프로젝트 Editor 어셈블리, 독립 엔진 구현으로 분리한다. |

## 검토 이미지

Assets/Scenes/L0.unity에서 전신 카메라가 기본이다. Tools/Phase L0/Capture review images는 이 씬을 열고 PhaseL0/Review에 1024×1024 PNG를 생성한다. 편집 중인 씬을 먼저 저장한다. 중립 배경, 흰색 방향광, 동일한 직교 카메라 계열로 비교한다. FBX 내부 조명·카메라와 물리 보조 메시 렌더러는 씬 인스턴스에서 비활성화했다. 원본 모델의 스킨과 블렌드셰이프를 그대로 사용한다.

Review 폴더는 시각 검토용이다. 승인된 PNG는 이후 재캡처 대상과 별도 경로에 보존한다. 재질별 텍스처·색·알파 범위는 MaterialMapping.md에 기록했다.
