// 매화 전용. 촬영한 정면과 측면에서 얻은 기준점에 맞춰 눈 주변을 함께 이동한다.
#include <cmath>
#include <algorithm>
#include <iostream>
#include <iomanip>
using namespace std;
double sq(double x){return x*x;}
double bell(double x,double r){return exp(-sq(x/r));}
double smooth(double x){
    x=clamp(x,0.,1.);
    return x*x*(3-2*x);
}
int main(){
    ios::sync_with_stdio(false);
    cout<<setprecision(12);
    double X,Y,Z;
    while(cin>>X>>Y>>Z){
        double x=abs(X)*500,d=Y*500,y=860-Z*500;
        double front=smooth((-d-1)/16);
        double eye=smooth((y-57)/24)*smooth((117-y)/15);
        double side=smooth((x-20)/19);
        double dx=smooth((y-49)/32)*smooth((128-y)/29)*(.208*x-3.6*side)*smooth((32-d)/44);
        dx-=2.38*bell(y-111,8)*smooth(x/22)*smooth((24-d)/28);
        dx+=.89*bell(y-121,5)*smooth(x/18);
        dx+=2.88*bell(y-60,19)*smooth(x/32);
        dx+=1.85*bell(y-95,9)*smooth((x-17)/9)*front;
        double dy=-front*(4.95*eye+2.25*bell(y-84,5)+1.85*bell(y-118,6));
        dy+=front*(1.82*bell(y-101,4)*smooth(x/11)-.4*bell(y-91,3)+.89*bell(x-16,5)*bell(y-91,4));
        dy+=front*bell(y-96,8)*(.56*bell(x-8,5)-1.65*smooth((x-17)/10));
        // 45도와 측면에서 눈 바깥쪽이 너무 뒤로 감기지 않게 한다.
        double depth=eye*(2.25-8.1*smooth((x-4)/24))*smooth((-d-3)/21);
        depth+=front*(.92*bell(y-90,6)*bell(x-10,7)-1.07*bell(y-99,6)*bell(x-23,9));
        depth+=front*(.86*bell(y-96,6)*bell(x,9)-3.15*bell(y-106,4.2)*bell(x,4)
                     -1.35*bell(y-114,3.5)*bell(x,9)+2.5*smooth((y-119)/11)*bell(x,15));
        cout<<copysign(x+dx,X)/500<<' '<<(d+depth)/500<<' '<<(860-y-dy)/500<<'\n';
    }
    return cin.eof()?0:1;
}
