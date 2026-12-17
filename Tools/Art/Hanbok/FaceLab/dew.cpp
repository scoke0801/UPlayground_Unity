// 매화 Dew. 입력은 Pearl 기준 월드 좌표, 단면의 단위는 mm.
// 얼굴 원점은 턱끝이며 h는 위쪽, d는 정면으로 갈수록 증가한다.
#include <iostream>
#include <iomanip>
#include <cmath>
#include <algorithm>
using namespace std;
double s(double u){u=clamp(u,0.,1.);return u*u*(3-2*u);}
double g(double x,double w){return exp(-x*x/(w*w));}
double mix(double a,double b,double t){return a+(b-a)*t;}
struct Point{double h,d;};
template<size_t N> double curve(const Point(&p)[N],double h){
    int i=0;
    while(i<int(N)-2 && h>p[i+1].h)++i;
    auto a=p[max(0,i-1)],b=p[i],c=p[i+1],d=p[min(int(N)-1,i+2)];
    double l=c.h-b.h,t=clamp((h-b.h)/l,0.,1.);
    return mix(b.d,c.d,s(t))+t*(1-t)*l*((1-t)*(c.d-a.d)/(c.h-a.h)-t*(d.d-b.d)/(d.h-b.h));
}
// 미간에서 코끝, 비주, 인중과 윗입술로 이어지는 중심선과 옆 단면을 분리한다.
constexpr Point mid[]={{0,60},{3,63.6},{8,65.8},{13,67.1},{17,68.2},{21,70.4},{24,73.1},{26.7,75.6},
 {28,75.8},{29.5,75},{31,79.1},{33,80.3},{36,80.65},{39,81.65},{43,84.2},{48,88.8},
 {52,92.0},{53.5,92.35},{55,91.5},{58,87.7},{62,83.5},{68,78.7},{74,76.1},{80,75.4},{90,77},{105,80.6},{120,82.2}};
constexpr Point flank[]={{0,57},{10,62},{15,65},{22,68},{29,69.85},{36,72},{43,74.2},{53,75.6},{60,74.6},{70,71.9},{80,70.9},{92,73.7},{108,79.8}};
constexpr Point cheek[]={{12,47},{19,54},{23,58.6},{28,61.4},{34,63.5},{40,64.9},{48,66.1},{54,66.25},{60,65.55},{68,64.1},{85,64.2}};
double plane(double x,double h){
    double c=curve(mid,h),a=curve(flank,h),b=curve(cheek,h);
    double w=10.7+3.4*g(h-78,12)+1.2*g(h-30,8);
    double outer=a-(a-b)*pow(x/38.,1.72);
    return outer+(c-a)*g(x,w);
}
void sculpt(int i,double &X,double &Y,double &Z){
    double x=abs(X)*1000,h=Z*1000-1458,d=-Y*1000;
    double dx=0,dh=0,dd=0;
    bool skin=i<8009||i>=14245;
    double front=s((d-15)/27);
    double eye=g(h-79,25)*s((x-5)/19)*s((79-x)/15)*front;
    double jaw=s((66-h)/38)*s((d+12)/46);
    if(i<0){
        return;
    }
    if(skin){
        double target=plane(x,h);
        double weight=s((d-42)/22)*s((54-x)/17)*s((h-22)/18)*s((75-h)/17);
        //  눈구멍과 입 안쪽의 깊이를 평면 투영으로 없애지 않는다.
        if(i>=5898 && i<7304)weight*=s((67-h)/8);
        if(i>=7304 && i<=8006){
            int r=(i-7304)/54;
            double a=(i-7304)%54;
            double top=cos((a-8)*6.28318530718/54.);
            constexpr double upper[]={81.1,80.65,80.5,80.33,79.8,78.94,77.92,76.65,75.9,74.45,72,70.45,69.5,67};
            constexpr double lower[]={68.8,70.25,72.55,74.9,75.85,75.8,75.55,75.25,74.6,73.25,71.1,69.7,68.6,67};
            double depth=top>0?upper[r]:lower[r];
            double base=curve(flank,h)-.006*x*x;
            target=mix(base,depth,g(x,11.5));
            if(r>=7)target-=max(0.,min(6.,(r-7)*1.43))*(1-g(x,11.5));
            weight=s((d-48)/15)*mix(.05,1.,s((r+.1)/4));
        }
        dd=(target-d)*weight;
        dd-=front*(2.5*g(h-14,25)*g(x,44)+1.3*g(h-28,17)*g(x-25,22))*(1-weight);
        dd-=front*(1.1*g(h-79,14)*g(x,12)+1.55*g(h-50,17)*g(x-50,14))*(1-weight);
        dx+=1.6*g(h-42,20)*s(x/42)*front-.27*g(h-17,10)*s(x/21)*jaw;
        dh+=0.52*g(h-15,12)*s(x/28)*s((60-d)/24);
        // 후두부와 관자놀이 단면을 둥글게 잇는다.
        dx+=1.4*g(h-129,36)*s(x/68);
        dd-=2.8*g(h-107,39)*s((-d-20)/54);
    }
    if(i>=13485 && i<13745){
        dd= i>=13705 ? -0.93 : -0.52-1.75*s(x/12);
    }
    double e=eye;
    if(!skin && x>14 && x<72 && h>56 && h<120)e=1;
    dx-=e*(1.6*s((x-26)/30)+.3);
    dd+=e*(-.8+1.45*s((h-75)/17)-1.4*s((x-48)/18));
    dh+=e*(1.8+.65*s((x-33)/25));
    X=copysign(x+dx,X)/1000;Y=-(d+dd)/1000;Z=(h+1458+dh)/1000;
}
int main(){
    ios::sync_with_stdio(false);cout<<setprecision(12);
    double x,y,z;int i;
    while(cin>>i>>x>>y>>z){
        sculpt(i,x,y,z);
        cout<<x<<' '<<y<<' '<<z<<'\n';
    }
    return cin.eof()?0:1;
}
