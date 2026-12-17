// Petal의 정면 좌표를 기준으로 두상 단면을 보정한다. 한 칸은 2mm.
#include <algorithm>
#include <cmath>
#include <iomanip>
#include <iostream>
using namespace std;
double s(double u){u=clamp(u,0.,1.);return u*u*(3-2*u);}
double g(double a,double b){return exp(-a*a/(b*b));}
// 이마, 눈, 볼, 입, 턱 단면에서 정한 앞뒤 이동량을 매끄럽게 잇는다.
const double rows[][10]={
// 높이, 중앙, 6, 12, 18, 24, 28, 32, 36, 41
 {52, 0,0,0,0,0,0,0,0,0},
 {65,-1,-1,-1,0,1,1,0,-1,0},
 {75,-1,-.6,.8,2.4,4,4,3.8,2.8,0},
 {82,-1,-.4,1.4,3.1,4.5,5,4.6,3.2,0},
 {87,-.5,.5,2,3.2,4.5,5.2,5.4,4,0},
 {91, .3,1.5,3.2,4.75,6,6.6,6.5,4.7,0},
 {98, 1.4,2.8,5.3,7.3,8.1,8.1,7,4.8,0},
 {103,-.3,1.1,4.3,6.1,7.1,6.8,5,3,0},
 {107,-2,-.5,3,5,5.7,4.2,1.6,0,0},
 {112,-1.1,.4,2.5,3.2,2.3,.2,-1,0,0},
 {116,0,1.5,2.8,2.9,1.6,0,0,0,0},
 {121,.4,1.1,1.9,2,1,0,0,0,0},
 {127,.9,1,1.4,.4,0,0,0,0,0},
 {134,.7,.7,.4,0,0,0,0,0,0}};
const double cols[]={0,6,12,18,24,28,32,36,41};
double offset(double x,double y){
    double a=0,w=0;
    for(auto &row:rows){
        double b=0,z=0;
        for(int i=0;i<9;++i){
            double k=g(x-cols[i],4.6);
            b+=row[i+1]*k; z+=k;
        }
        double k=g(y-row[0],4.0);
        a+=k*b/z;w+=k;
    }
    return a/w;
}
int main(){
    ios::sync_with_stdio(false);
    cout<<setprecision(12);
    double X,Y,Z;
    int inner;
    while(cin>>X>>Y>>Z>>inner){
        double x=abs(X)*500,d=500*Y,y=860-500*Z;
        double f=s((-d-3)/18);
        double dd=f*offset(x,y);
        dd+=inner*(.98-.095*(y-91))*g(y-91,8);
        dd+=f*(2.25*g(y-68,6)*g(x-31,10)-.95*g(y-109,6)*g(x-23,8));
        double dx=(.78*g(y-118,10)+.58*g(y-106,6)-.72*g(y-94,10)-1.24*g(y-73,9))*s(x/24)*s((15-d)/24);
        double dy=2.6*g(y-102,5)*g(x,5)*f-1.15*s((y-117)/15);
        cout<<copysign(x+dx,X)/500<<' '<<(d+dd)/500<<' '<<(860-y-dy)/500<<'\n';
    }
    return cin.eof()?0:1;
}
