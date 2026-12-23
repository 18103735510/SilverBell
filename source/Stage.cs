using System;
partial class Dragon {
 long awake,hover;
 static double Ease(double t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
 // Filter brief tool bursts and pauses only. Completion, drag and taps bypass this.
 bool workShown,workPending;
 long workSince;
 DateTime spokeAt;
 int WorkPose(long now,bool requested){
  if(requested!=workPending||now<workSince){workPending=requested;workSince=now;}
  if(now-workSince>=(requested?420:950))workShown=requested;
  return workShown?1:10;
 }
 int State(long now){
  if(sample>=0)return sample;
  if(drag&&moved)return 13;
  if(reaction!=null&&now-reactAt<reaction.Duration)return 14;
  if(now-landed<settle.Duration)return 15;
  if(follow&&attached&&now>=entry&&now-entry<1580)return 11;
  if(Special)return bonusFace;
  if(limits.Low&&(!Busy||now<lowUntil))return 2;
  if(Busy){
   double elapsed=(DateTime.UtcNow-spokeAt).TotalSeconds;
   return WorkPose(now,executing||waitingTool||(elapsed>=0&&elapsed<2.3));
  }
  workPending=workShown=false;
  if(DateTime.UtcNow<celebrate)return 3;
  if(now-awake>360000)return 12;

  return Late?5:0;
 }
}
