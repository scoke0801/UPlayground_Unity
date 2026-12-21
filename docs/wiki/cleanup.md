# 문서와 산출물 정리 기록

정리 작업의 결론만 남긴다. 세부 기록 원문은 Git 이력(커밋 `fcb56f6a`의 이 파일)에 있다.

| 날짜 | 정리 | 남은 영향 |
|---|---|---|
| 2026-12-20 | [AI 작업 부산물 정리와 제작 도구 경로 이전](../work-status/output-cleanup-20261220.md). 프로젝트 촬영·Codex·Claude 부산물 32,895개(5.59GiB), ArtSource 부산물 80개(22.5MiB) 삭제 | 시그니처·카메라 시험장 39개 파일을 `docs/ArtSource`로 이전. BlackPlum·Hanbok 보존. Codex 사본 269개 확인. 삭제 프레임은 재촬영이 필요할 수 있음 |
| 2026-12-18 | 사용자 승인으로 P09 촬영 원시 `surface.bin`·`poses.bin`(7.76GiB), 문서가 인용하던 `output/`의 24시간 지난 파일(4.77GiB), 전달 ZIP 4개(매화 Dew·Naru·BlackPlum 2개, 0.63GiB) 삭제. 상태 문서 28개의 끊긴 링크 272개를 설명으로 바꿈. 목록은 `output/OutputCleanup_20261218/manifest_2.csv`(ZIP 일부 포함) | Git으로 복구 불가. 지난 P09 촬영의 천 교차 재분석과 삭제한 씬 백업 비교는 다시 촬영·생성해야 함 |
| 2026-12-18 | 문서가 인용하지 않는 `output/` 폴더, `output/dew`의 중간 렌더, `ArtSource/`의 `.blend1` 16,303개(6.18GiB) 삭제. Git 무시 파일 중 수정 후 24시간이 지난 것만 대상. 목록은 `output/OutputCleanup_20261218/manifest.csv`(Git 무시) | Git으로 복구 불가. 참조 영상, P09 촬영 원시 `.bin`, 전달 ZIP, 문서가 인용하는 `output/` 폴더는 보존 |
| 2026-12-13 | 중간 산출물 4,424개(1.17GiB) 정리 후 사용자 요청으로 수정 후 24시간 이상 지난 검증 사진 3,314개·영상 64개 추가 삭제(988MiB). 상태 문서 46개에서 링크 967개를 설명으로 바꾸고 삭제 대상 잔여 0건 확인 | 추가 삭제분 중 `docs/work-status/` 1,319개는 정리 전 Git 이력에서 조회 가능. `output/` 2,059개는 Git 미추적. 검수 대기 표시가 있는 자료, 설계 원본, 씬 백업과 실행 중인 Unity의 `Temp/` 보존 |
| 2026-12-11 | 위키를 작업 일지에서 현재 판정 색인으로 재작성(월드·아트 129KB → 약 11KB, 전투 35KB → 약 8KB, 개발 32KB → 약 5KB). 위키·하네스·테스트 지침·상태 문서 규칙에 제자리 갱신, 페이지 24KiB 상한, `output/` 수명, 근거 파일 용량 기준을 넣고 하네스 자체 검사에 위키 전체 링크·크기 검사를 추가 | 콘텐츠·NPC·플레이어 페이지와 64KiB 초과 상태 문서는 다음 수정 때 같은 규칙으로 나눈다 |
| 2026-12-11 | 사용자 지시로 `output/`의 미참조 중간본·백업 30개 폴더(1.02GiB)와 도구 결과 폴더 `ReactiveEnvironment`·`lake-waterfall`·`WorldBuilder`·`NpcDailyAnimations`·`ToonWaterWorld`(5.66GiB) 삭제. 파일 3,215개. 삭제 전 범위·당일 수정·링크 0건 확인. 목록은 `output/OutputCleanup_20261211/manifest.csv`(Git 무시) | 위 다섯 폴더를 인용하던 상태 문서의 근거 링크는 끊겼다. 해당 도구는 결과 폴더를 직접 만들어 재실행에는 지장 없음. 오늘 수정된 `RiverBasinWorld`·`harness`는 보존 |
| 2026-12-05 | 프로젝트 밖 `BuildOutput`(약 10.87GiB)과 output의 P09 Editor 스냅샷·진단 빌드 실행 파일 1,028개 삭제. [삭제 목록](../work-status/output-cleanup-20261205.csv) | P09 실행 재현은 재빌드 필요. [P09 상태](../work-status/open-world/WORLDBUILDER_P09.md) |
| 2026-11-13 | `output/`에서 당일 수정분 외 23,082개(약 27GB) 삭제. 이전에 보존하던 before·backup·patch·무기 조사 원자료·이전 정리 manifest가 포함됨 | Git으로 복구 불가. 과거 output 근거를 인용한 기록은 현재 코드·에셋과 상태 문서로 다시 판단한다 |
| 2026-11-11 | `docs/`·`output/` 조사 후 분야별 위키 신설. 구 전투 밸런스 가이드·구 대사 추출본·차기 프로젝트 검토를 `docs/_archive/`로 이동하고 원래 경로에 안내 스텁을 남김. 사이클 시스템을 현행 경로로 안내하던 `Assets/docs` 18개 문서 정리 | `_archive/`는 현재 지시로 쓰지 않는다 |

[위키 시작](README.md)
