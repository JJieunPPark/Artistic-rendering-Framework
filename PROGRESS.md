# Development Progress

Last Updated: 2027-01-01

## Environment

- Unity: 6000.6.3f1
- URP: 17.6.0
- Branch: experiment/unreal

## Completed

- [x] L0 Baseline
- [x] L1 Material / Face
- [x] L2-1 Direct Light / Form Shadow
- [x] L2 Artistic Lighting Editor
- [x] Unity 6.6 Migration
- [x] L2-2 Cast Shadow
- [x] R1 Unity 6.6 호환성 리팩토링 (FindObjectsByType 3곳 수정, L2 HLSL 4개 LF 고정)
- [x] R2 엔진 의존성 분석 — [함수별 의존성 및 R3·R4 분리 계획](ARCHITECTURE.md#r2-엔진-의존성-분석) 문서화. 소스 변경 및 실행 검증 없음.
- [x] R3 엔진 독립 HLSL Core 분리 — [LayerLighting.hlsl 계산부와 Hooks 경계](ARCHITECTURE.md#r3-엔진-독립-hlsl-core)
- [x] R4 [Unity / URP / lilToon Adapter 분리](ARCHITECTURE.md#r4-unity--urp--liltoon-adapter) — 기존 진입점 및 Core 유지
- [x] P1 [LAMPT Artistic Rendering 0.1.0-preview.1](Packages/com.lampt.artistic-rendering/README.md) 임베디드 UPM 패키지화
- [x] ASE v0.1 — 재질별 토글과 Form Shadow 이방성 침식 구현. Unity DX12 셰이더 컴파일 및 활성화 확인.
- [ ] ASE 시각적 품질, 카메라 의존성, GPU 성능 검증
- [x] P2-1 [Unreal Engine 5.9 호환성 분석](ARCHITECTURE.md#p2-1-unreal-engine-59-호환성-분석) — Core 공유 경로와 Custom 노드 호출 방식 검토. Deferred 표면에서 VSM 가시도 직접 접근 제한 확인. 정적 분석만 수행.

## Current Features

- Direct / Form / Cast 독립 마스크
- URP Shadow Map 연동
- 독립적인 색상 및 강도 제어
- Threshold / Softness / Opacity
- Blend Mode / Light Influence
- EditorWindow 및 Inspector 연동
- 마스크 디버그 모드
- 머티리얼 일괄 편집
- Undo / Redo

## Validation

- P1 기존 프로젝트 복사본의 Unity 6000.6.3f1 배치 검증에서 Embedded 인식, C# 및 셰이더 32패스 컴파일, 재질 59개 연결, 두 씬 각 29개 편집 대상 확인. 초기 Shader Unsupported 경고는 재로드에서 재현되지 않았다. 원본 프로젝트의 열린 에디터 재임포트와 시각 결과는 미확인.

- R4 Unity 6000.6.3f1 / URP 17.6.0에서 C# 컴파일 및 L2 셰이더 4개 각 8패스 컴파일 통과. 각 셰이더의 L2 속성 23개 확인. 시각 비교 미실시.

- R3 Unity 6000.6.3f1 / URP 17.6.0에서 L2 셰이더 4개 각 8패스 컴파일 통과. 기존 Core 4함수 변경 없음. 렌더링 픽셀 비교는 미실시.

- Cast OFF 상태 RGB 픽셀 차이 0
- Direct / Form 마스크 독립성 확인
- 투영 그림자 및 Bias 반응 확인
- 29개 머티리얼 일괄 변경 확인
- Scene View / Game View 갱신 확인
- 셰이더 및 C# 컴파일 오류 없음
- R1 Unity 6000.6.3f1 / URP 17.6.0에서 C# 및 L2 셰이더 4개(각 8패스) 컴파일 통과. 시각 검증은 개발자 진행 예정.

## Known Issues

- 낮은 Bias에서 자기 그림자 현상
- 높은 Bias에서 접촉 그림자 손실

## Next Tasks

- [ ] R0 개발 문서 작성
- [ ] P1-1 외부 프로젝트 설치 검증 — [설치·재질 테스트 절차](Packages/com.lampt.artistic-rendering/README.md) 작성 및 경로 점검 완료. 외부 Embedded 설치와 Local 연결 실측 대기. Local은 lilToon 임포터의 가상 경로 파일 접근 확인 필요.
- [ ] P2-2 HLSL Core 컴파일 검증 진행 중 — 9개 함수 DXC 예상값 일치, 격리 에디터 SM6 및 Windows Cook SM5·SM6 통과. SDK 부재로 플러그인 빌드·매핑 및 실제 프로젝트 Cook 미검증.

## Deferred Features

- Deep Shadow / AO
- Specular / Anisotropic
- Rim / Fill / Bounce Light
- Artistic Highlight
- Brush-based Shadow
- Double Outline
- Screen-space Compositing

## Development Policy

기본 기능과 연구 환경을 먼저 구축한다.
리팩토링 및 모듈화 이후 핵심 알고리즘을
개발자가 직접 연구하고 개선한다.
