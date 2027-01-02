using System;

// 게임 난이도와 독립된 테스트 입력 설정. 공격을 새로 인식할 때만 한 번 추첨한다.
public sealed class DuelPolicy
{
    static readonly string[] Order = { "회피", "가드", "맞공", "회피", "가드", "회피", "맞공", "가드" };
    readonly Random random;
    readonly float delay;
    readonly double mistake;
    int index;

    public DuelPolicy(string profile, int seed)
    {
        random = new Random(seed);
        switch (profile)
        {
            case "baseline": delay = .30f; mistake = 0; break;
            case "beginner": delay = .48f; mistake = .30; break;
            case "normal": delay = .32f; mistake = .15; break;
            case "expert": delay = .18f; mistake = .04; break;
            default: throw new ArgumentException("알 수 없는 프로필 " + profile);
        }
    }

    public string Next()
    {
        string choice = Order[index++ % Order.Length];
        return choice != "맞공" && random.NextDouble() < mistake ? "실수" : choice;
    }

    public bool Ready(float elapsed) { return elapsed >= delay; }
}
