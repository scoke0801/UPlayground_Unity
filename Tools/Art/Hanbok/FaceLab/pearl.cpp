// Silk 얼굴의 세로 단면을 설계하고 주변 부품에 같은 변위를 전달한다.
#include <algorithm>
#include <cmath>
#include <iomanip>
#include <iostream>
using namespace std;
double g(double v,double r){return exp(-v*v/(r*r));}
double s(double t){t=clamp(t,0.,1.);return t*t*(3-2*t);}
// 비근, 코끝, 비주, 윗입술, 아랫입술, 턱끝의 높이와 깊이. 단위는 2mm.
constexpr double profile[][2]={
 {76,40.6},{81,39.8},{87,38.4},{91,38.1},{95,38.9},{98,40.3},
 {100,41.2},{102,43.05},{103.5,44.15},{104.5,44.04},{106.6,42.65},
 {109.6,40.35},{112,40.25},{113.9,40.15},{115.4,39.4},
 {116.5,38.05},{117.4,38.2},{118.65,38.45},{119.7,37.87},
 {121.5,35.6},{123.4,34.8},{127.6,34.45},{129.7,33.96},{131,33.0},{132.5,30.5}};
double curve(double y){
    constexpr int n=sizeof(profile)/sizeof(*profile);
    int i=0;
    while(i<n-2 && profile[i+1][0]<y)++i;
    auto a=profile[max(0,i-1)], b=profile[i], c=profile[i+1], d=profile[min(n-1,i+2)];
    double h=c[0]-b[0], t=clamp((y-b[0])/h,0.,1.);
    return b[1]+(c[1]-b[1])*s(t)+t*(1-t)*h*((1-t)*(c[1]-a[1])/(c[0]-a[0])-t*(d[1]-b[1])/(d[0]-b[0]));
}
int main(){
    ios::sync_with_stdio(false);
    cout<<setprecision(12);
    double X,Y,Z;
    int kind;
    while(cin>>X>>Y>>Z>>kind){
        double x=abs(X)*500,d=Y*500,y=860-Z*500;
        double f=s((-d-12)/15);
        double dy=0,dd=0,dx=0;
        if(kind==2){
            // 옆머리의 끝은 광대 옆에 두고 눈을 가리는 중간 부분을 뒤로 넘긴다.
            double t=s((x-16)/11)*s((-d-12)/20)*g(y-96,18);
            dd=12.2*t-2.6*s((x-22)/12)*g(y-74,11)*g(d+23,18);
            dx=2.45*t+1.6*s((x-23)/10)*g(y-76,12)*g(d+25,17);
            dy=-1.9*t;
        }else{
            double nose=g(y-103.4,5.4);
            double cheek=g(y-104,9);
            double chin=s((y-119)/11);
            double center=curve(y);
            double blend=f*s((y-90)/8)*s((13-x)/11)*s((-d-26)/7);
            if(kind==0){
                double target=center-(.021*x*x+(.23+3.1*nose)*(1-g(x,4.2)));
                dd+=(-target-d)*blend*.97*s((115.5-y)/3);
            }
            dd+=f*((1.14*g(y-115.85,2.1)+.96*g(y-122.1,2.1)-.48*g(y-128.8,3.25))*g(x,10)
                -.43*cheek*g(x-19,9)+.7*g(y-91,8)*s((x-19)/12));
            dy=f*(-.64*chin-.65*g(y-117,3)+.92*g(y-91,9));
            dx=f*(.95*g(y-113,9)*s(x/14)-.7*g(y-93,13)*g(x-21,11));
        }
        cout<<copysign(x+dx,X)/500<<' '<<(d+dd)/500<<' '<<(860-y-dy)/500<<'\n';
    }
    return cin.eof()?0:1;
}
