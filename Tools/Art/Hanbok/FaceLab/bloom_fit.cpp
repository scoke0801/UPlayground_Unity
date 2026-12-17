// 매화 Bloom 전용. 월드 좌표(m)를 원화 좌표(한 칸 2mm)로 변환한다.
#include <algorithm>
#include <cmath>
#include <iostream>
#include <iomanip>
#include <string>
using namespace std;

double sq(double x) { return x*x; }
double ease(double t) {
    t=clamp(t,0.,1.);
    return t*t*(3-2*t);
}

// 턱끝 기준 두상 높이 2%, 5%, ... 35%에서 앞쪽 단면의 반폭(%).
// 세 모델 모두 월드 Y가 두상 높이의 -12%보다 작은 평면 교차점만 집계.
double fitWidth(double h) {
    constexpr double bloom[]={5.87,11,15.44,18.85,21.91,25.09,28.09,30.04,31.61,32.68,32.89,33.46};
    constexpr double nenmir[]={5.69,12.09,17.72,22.79,26.74,29.38,31.25,32.68,34.01,35.03,36.03,37};
    constexpr double bokusei[]={4.68,10.26,15.24,19.85,23.91,26.91,29.13,30.91,32.18,33.31,34.31,35.32};
    double sum=0, weights=0;
    for(int i=0;i<12;++i) {
        double w=exp(-sq((h-2-3*i)/4.2));
        sum+=w*((nenmir[i]+bokusei[i])*.5/bloom[i]-1);
        weights+=w;
    }
    return .69*sum/weights*ease(h/8)*ease((33-h)/13);
}

int main() {
    ios::sync_with_stdio(false);
    cout<<setprecision(12);
    double X,Y,Z,height;
    if(!(cin>>height) || height<.15 || height>.25) return 1;
    while(cin>>X>>Y>>Z) {
        double x=abs(X)*500, d=Y*500, y=860-Z*500;
        double h=100*(Z-1.4544472)/height;
        auto g=[&](double u,double v,double w,double r){
            return exp(-sq((x-u)/w)-sq((y-v)/r));
        };
        double front=ease((-d-5)/12);
        double jaw=fitWidth(h)*ease((-d+1)/13)*ease(x/17);
        double eye=front*ease((y-80)/8)*ease((109-y)/7)*ease((34-x)/6)*ease(x/7);
        double lip=front*g(0,118.6,10,4.5);
        // 3차원 변위장을 공유해 속눈썹, 안구, 입술도 피부와 같이 이동한다.
        double dx=x*jaw-.061*(x-16.4)*eye+.18*x*lip;
        double dy=eye*(.10*(y-95.2)+.058*(x-16.4))-.98*ease(x/5.8)*lip;
        double depth=front*(1.08*g(0,125,8,4.5)-.52*g(0,120.5,7,3.2)
                    -.58*g(19,106,12,8)+.55*g(0,105,3.4,3.6));
        cout<<X+(X<0?-dx:dx)*.002<<' '<<Y+.002*depth<<' '<<Z-.002*dy<<'\n';
    }
    return cin.eof()?0:2;
}
