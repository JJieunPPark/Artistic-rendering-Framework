# 추가 모델 비교
Sources 아래에 모델별 폴더를 만들고 FBX와 외부 텍스처의 상대 경로를 유지하거나 원본 VRM을 복사한다. CharacterComparison 씬에서 Project 창의 모델을 선택한 뒤 Tools → Character Comparison → Add selected model을 실행한다. 표시 상태를 확인한 후 씬을 저장한다.

모델별 Materials 폴더에 Face, Skin, Hair, Eyes, Clothing, Metal, Unclassified 분류가 생성된다. 분류는 이름 기반 초안이며 Project 창에서 복사본을 적절한 폴더로 이동할 수 있다. 기본 텍스처, 타일링, 오프셋과 색을 연결한다. 투명 모드, 마스크와 광택은 모델별 검토 대상이다.

Hierarchy의 Comparison Subjects 직계 자식을 선택하고 Show selected subject로 전환한다. 다섯 카메라와 흰색 방향광을 공유한다. 비교용 부모의 위치와 균일 스케일로 중심과 키를 맞춘다. 소품이 크거나 정면축이 다르면 이 부모를 조정한다.

FBX 최초 임포트는 원본 노멀과 탄젠트 및 블렌드셰이프를 가져온다. 원본에 없는 데이터는 복원할 수 없다. UniVRM 0.131.4는 탄젠트를 재계산하므로 직접 선택한 VRM에 원본 TANGENT 또는 세 번째 이상의 UV 채널이 있으면 등록을 중단한다. 이 경우 원본 채널을 보존한 FBX를 사용한다.
