# LAMPT Artistic Rendering

Unity URP에서 lilToon의 Direct Light, Form Shadow, Cast Shadow 레이어를 편집하는 임베디드 UPM 패키지다.

## Anisotropic Shadow Erosion (ASE) v0.1 프로토타입

재질 Inspector에서 **Anisotropic Shadow Erosion**을 켜면 Form Shadow의 일부가 결 방향에 따라 옅어진다. 기본값은 꺼짐이다. Form Shadow 뷰에서 토글 전후를 비교할 수 있다.

lilToon 어댑터는 월드 위치와 UV0의 화면 미분으로 V축 방향을 구한다. UV가 퇴화하거나 접선이 너무 짧으면 기존 마스크를 유지한다. Core는 UV0의 U값으로 만든 가상 요철과 광원·시선의 하프 벡터로 이방성 분포를 계산해 Form 마스크를 줄인다. Direct와 Cast 마스크는 그대로 유지하며, 겹침 뷰에는 변경된 Form 마스크가 반영된다.

Unity DX12에서 셰이더 컴파일과 활성화를 확인했다. 시각적 품질, 카메라 의존성 및 GPU 성능은 아직 검증하지 않았다.

## P1-1 외부 프로젝트 설치 가이드

대상은 LAMPT Artistic Rendering 0.1.0-preview.1이다. 기존 프로젝트 복사본에서 **Embedded** 설치를 검증했다. 다른 프로젝트에서의 설치와 외부 폴더를 연결하는 **Local** 방식은 아직 실측하지 않았다.

### 1. URP와 lilToon 준비

1. 기준 환경은 Unity 6000.6.3f1, URP 17.6.0이다. 신규 프로젝트는 Universal 3D 템플릿으로 시작한다. 기존 프로젝트라면 Graphics와 현재 Quality에서 실제 적용되는 렌더 파이프라인이 URP인지 확인한다.
2. Package Manager에서 jp.lilxyzw.liltoon 2.4.1이 이미 설치돼 있으면 재설치하지 않는다. Assets판 등 다른 설치본이 있으면 중복 설치를 피하고 먼저 버전과 설치 방식을 확인한다.
3. 미설치 상태라면 Git이 사용 가능한 환경에서 **Window → Package Manager → + → Install package from git URL**을 열고 아래 주소를 입력한다. LAMPT의 package.json은 버전만 선언하며 Git 공급원은 프로젝트가 지정한다.

```text
https://github.com/lilxyzw/lilToon.git?path=/Assets/lilToon#e698a2f791bd28dd1aabf227c74f14bedeca3587
```

4. 임포트가 끝나면 Package Manager에서 lilToon 2.4.1과 URP 버전을 확인한다. Console에 의존성 또는 C# 오류가 있으면 LAMPT 설치 전에 원인을 확인한다.

### 2. 로컬 패키지 설치 방법 선택

한 프로젝트에는 아래 방법 중 하나만 사용한다. 이전 Assets판과 함께 두면 GUID와 어셈블리가 충돌할 수 있다.

**A. Embedded — 먼저 확인할 기준 경로**

1. 원본의 `Packages/com.lampt.artistic-rendering/` 폴더만 .meta 파일까지 포함해 대상 프로젝트의 `Packages/` 아래로 복사한다. 원본 프로젝트의 Assets, manifest.json, packages-lock.json은 복사하지 않는다.
2. 대상 프로젝트에서 `Packages/com.lampt.artistic-rendering/package.json`이 바로 보여야 한다. 패키지 폴더 이름을 변경하거나 중첩하지 않는다.
3. Unity에서 임포트가 끝나면 Package Manager의 In Project에서 **LAMPT Artistic Rendering 0.1.0-preview.1**과 Embedded 표시를 확인한다.

**B. Local — 외부 폴더 연결 시험**

1. Embedded 설치가 없는 프로젝트에서 패키지 사본을 프로젝트 바깥의 고정된 폴더에 둔다.
2. **Window → Package Manager → + → Install package from disk**에서 그 폴더의 `package.json`을 선택한다. In Project에서 Local로 인식되는지 확인한다. 연결된 폴더를 이동하거나 삭제하면 참조가 끊어진다.
3. 아래 셰이더 생성까지 성공해야 Local 설치를 통과한 것으로 기록한다. lilToon 2.4.1의 lilShaderContainerImporter는 ctx.assetPath를 기준으로 StreamReader와 File.Exists를 사용한다. 외부 폴더의 실제 위치와 Unity의 가상 Packages 경로가 달라 파일을 찾지 못할 가능성이 있다. 이 경우 최초 오류와 누락 경로를 기록하고 Local 검증을 중단한다. lilToon 소스나 include 경로를 임의로 수정하지 않는다.

### 3. 커스텀 셰이더 생성 확인

lilToon의 임포터가 Runtime의 .lilcontainer를 자동 처리한다. 수동 셰이더 생성이나 Export Shader 작업은 필요 없다.

- Opaque와 Cutout은 공개 셰이더다. PassOpaque와 PassCutout은 내부 패스이며 셰이더 선택 메뉴에 나타나지 않는다.
- 컨테이너는 상대 경로로 lilCustomShaderDatas.lilblock, Adapters/lilToon/Artistic.lilblock 및 ArtisticHooks.hlsl을 사용한다. HLSL include는 `Packages/com.lampt.artistic-rendering/Runtime/` 기준이다.
- 임포트가 끝난 뒤 Console에서 컴파일 오류, 누락된 include, 지속되는 Shader Unsupported 경고를 확인한다. 아래 두 공개 셰이더가 선택되고 Inspector에 세 레이어가 표시되는지도 확인한다.

### 4. 모델 없이 Artistic Lighting 확인

1. 새 씬에 구체, 바닥 평면과 흰색 Directional Light를 배치한다. 구체가 평면 위에 그림자를 드리우도록 한다.
2. Project 창의 Assets 아래에서 **Create → Material**로 `LAMPT_Test.mat`을 만든다. Shader를 `Artistic/L2/lilToonOpaque`로 지정하고 구체와 평면에 할당한다. 알파 컷아웃 확인용은 별도 재질에 `Artistic/L2/lilToonCutout`을 지정한다.
3. **Tools → Artistic Lighting**에서 Material 범위와 LAMPT_Test를 선택한다. View를 Final Composite로 두고 기본적으로 꺼진 Direct Light와 Form Shadow를 하나씩 켠다. 색상이나 강도를 바꾸고 광원을 회전하며 Inspector와 화면이 함께 갱신되는지 확인한다.
4. URP 주광 그림자, 광원의 Shadows, 구체의 Cast Shadows 및 평면의 Receive Shadows를 켠다. Cast Shadow를 활성화한 뒤 Cast Shadow Mask에서 구체를 움직여 투영 위치를 확인한다. Final Composite로 돌아와 색상과 Undo를 확인한다. 창에서 광원을 조작하려면 해당 광원을 활성 씬의 Sun Source로 지정한다.
5. 씬을 저장하고 다시 열어 재질의 셰이더 참조, 레이어 값, Console 상태를 재확인한다. 설치 방식과 버전, 최초 오류 유무를 함께 기록한다.

### 경로 및 편집 범위

- 기존 연구 씬, 캐릭터, 텍스처, Assets/L2 경로에 대한 필수 참조는 없다. Application.dataPath는 최근 색상과 프리셋의 프로젝트별 설정 키에 사용한다.
- 창은 활성 씬 Renderer가 공유하는 Assets 아래의 독립 .mat 중 위 두 셰이더만 찾는다. No target이면 활성 씬, Renderer 할당, 셰이더 이름, 재질 저장 위치를 확인한다. FBX 내부 서브 에셋과 Packages 아래 재질은 대상에서 제외된다.
- Character 범위는 활성 씬의 모든 대상 공유 재질을 편집한다. 같은 재질을 사용하는 다른 씬에도 변경이 반영된다. Group은 기존 이름 규칙을 사용하므로 미등록 재질명은 Clothing으로 분류된다. 처음에는 Material 범위로 확인한다.

## 구성

- Runtime/Core는 엔진 독립 계산, Runtime/Adapters는 Unity URP 조회 및 lilToon 훅을 담당한다. Runtime은 셰이더 전용이다.
- Editor에는 lilToon.Editor를 참조하는 Editor 전용 Artistic.L2.Editor 어셈블리가 있다.
- 모델, 텍스처, 재질, 테스트 씬 및 lilToon 원본은 포함하지 않는다. lilToon의 라이선스와 고지는 [공식 저장소](https://github.com/lilxyzw/lilToon)와 설치된 의존성에서 확인할 수 있다.
