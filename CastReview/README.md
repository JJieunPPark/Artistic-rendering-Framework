# L2-2 Cast Shadow

Unity 6000.6.3f1 / URP 17.6.0 / lilToon 2.4.1. 기준은 experiment/unity-6.3의 65cbb20이다.

AruCastShadow 씬에서 Tools → Artistic Lighting을 열고 Cast Shadow의 Enabled를 켠다. 검증 씬은 AruLighting의 카메라를 캐릭터에 가깝게 옮기고 주광에 Soft Shadows를 설정했다. 검증용 재질 29개는 Assets/L2/Materials/Cast에 있다. CastPrimitives의 공용 Receiver는 Material Inspector에서 편집한다.

- Direct와 Form은 기존 N·L 마스크를 유지한다. Cast는 URP 주광의 MainLightRealtimeShadow와 거리 페이드를 사용한다. 광원 필터와 Bias는 그림자 맵 단계에 적용된다. Threshold와 Softness는 필터링된 가림률을 smoothstep으로 조절한다. 그림자 맵이 없으면 Cast는 0이다.
- Final Composite에서는 Cast가 활성이고 Opacity가 양수일 때만 lilToon의 디퓨즈 그림자 수신을 잠시 차단한다. 이후 원래 감쇠를 복원한다. 원본 알베도에서 독립적으로 계산한 Cast 색과 기존 Direct/Form 결과를 Cast 마스크 × Opacity로 보간한다. 따라서 완전한 가림과 불투명도 1에서는 Cast가 우선하며, 부분 가림에서는 두 색이 섞인다. Shadow Overlap Mask는 색상 및 불투명도 적용 전 Form × Cast다.
- 768×768 D3D11 캡처에서 BeforeDisabled와 Disabled는 실험 브랜치에 저장된 설정, BeforeLitDisabled와 LitDisabled는 Direct/Form 모두 끈 상태, BeforeFinal0와 Final0은 둘 다 켠 상태다. 세 쌍 모두 RGB 차이 0이다.
- Masks.png에서 왼쪽부터 첫 줄은 Form, Cast, 중첩이다. 둘째 줄은 합성, Form만 변경, 이어서 Cast만 변경한 결과다. 마지막 줄은 얼굴 Cast, 합성, 광원 그림자 해제 결과다. 비교색은 테스트 중에만 사용했다.
- Projection.png는 큐브 이동과 광원 그림자 해제, Bias/Normal Bias를 0/0, 0.05/0.4, 1/2로 바꾼 결과다. DepthBiasOnly와 NormalBiasOnly는 각각 한 값만 바꿨다. 낮은 바이어스의 가는 자기 그림자와 높은 바이어스의 접촉부 손실을 비교할 수 있다. 기준값은 0.05/0.4다.
- Live.png는 Unity 6.6 DX12에서 Scene View와 Game View의 실제 버퍼를 캡처한 결과다. 왼쪽은 Cast OFF, 오른쪽은 ON이다. Game View는 상하 방향을 바로잡고 축소했다. 창의 Edit 호출로 29개 재질에 일괄 적용하고 Undo → Redo → Undo로 전부 복원했다.
