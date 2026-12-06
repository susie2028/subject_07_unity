# 최고 기록 순위표 설정 (처음 한 번)

탈출에 성공하면 아이디를 적고 기록을 올릴 수 있고, 모든 플레이어의 TOP 10이 보입니다.
기록은 Unity Gaming Services의 **Leaderboards**(무료)에 저장됩니다.

## 1. 패키지
`Packages/manifest.json`에 `com.unity.services.leaderboards`가 들어 있습니다. 유니티를 열면 자동으로 설치됩니다.

## 2. 프로젝트를 Unity Cloud에 연결
1. **Edit → Project Settings → Services**를 엽니다.
2. 유니티 계정으로 로그인하고 조직을 고릅니다.
3. **Create project ID**(또는 기존 프로젝트 고르기) → **Link**를 누릅니다.

## 3. 순위표 만들기
1. 브라우저에서 https://cloud.unity.com 에 들어가서 방금 연결한 프로젝트를 엽니다.
2. 왼쪽 메뉴의 **Products**(또는 Explore Services)에서 **Leaderboards**를 켭니다.
3. **Create leaderboard**를 누르고 아래처럼 만듭니다.
   - Leaderboard ID: `subject07_clear` (철자 그대로)
   - Name: 아무거나 (예: 탈출 기록)
   - **Sort order: Ascending**: 시간이 짧을수록 위에 옵니다.
   - **Update type: Keep best score**: 그 사람의 가장 빠른 기록만 남깁니다.
4. Create 버튼을 누릅니다.

## 4. 확인
- 에디터에서 플레이해서 탈출한 뒤 아이디를 적고 **기록 등록**을 누릅니다.
- "등록 완료! N위"가 뜨면 성공입니다.
- 대시보드의 Leaderboards → `subject07_clear` → Entries에서도 기록을 볼 수 있습니다. 장난 기록을 지울 때도 여기서 지웁니다.
- "기록 서버에 연결할 수 없어요"가 뜨면 2번이나 3번이 안 된 것입니다. 콘솔의 `[순위표]` 경고에 이유가 나옵니다.

## 참고
- 로그인은 따로 없습니다. 브라우저(또는 PC) 하나가 플레이어 한 명이고, 그 사람의 가장 빠른 기록만 남습니다.
- 같은 브라우저에서 더 느린 기록으로 다른 아이디를 적으면 순위는 바뀌지 않습니다. 순위표에 보이는 아이디도 가장 빠른 기록을 올릴 때 적은 것으로 남습니다.
- 웹 빌드에서는 아이디 칸을 누르면 한글 입력이 되는 입력칸이 그 자리에 뜹니다. Enter를 누르면 등록됩니다.
