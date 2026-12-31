import React,{useEffect,useRef,useState} from "react";
import {toast} from "sonner";
import {Route,RotateCcw,CalendarCheck,Pause,Play} from "lucide-react";
import {Tool,Count,Notices} from "./common.jsx";
import {CourseList,SearchKeys} from "./search.jsx";
import "./explore.css";

function keyboard(action){
  return e=>{
    const key=e.key.toLowerCase();
    if(e.isComposing||e.altKey||e.shiftKey)return;
    if(e.ctrlKey&&key==="k"){e.preventDefault();action("plan")}
    if(e.ctrlKey&&key==="f"){e.preventDefault();action("find")}
    if(key==="f1"){e.preventDefault();action("keys")}
    if(key==="escape"){e.preventDefault();action("cancel")}
  };
}

export function CourseLookup({index,send}){
  useEffect(()=>{
    const onKey=keyboard(type=>{
      if(type==="find"||type==="cancel")send("close");
      if(type==="plan")send("plan");
    });
    document.addEventListener("keydown",onKey);
    return ()=>document.removeEventListener("keydown",onKey);
  },[]);
  return <CourseList lessons={index} label="搜索课程" onSelect={page=>send("open",{page})}>
    <SearchKeys action={()=>"打开"}/>
    <button onClick={()=>send("plan")}><CalendarCheck size={15}/>复习计划 <kbd>Ctrl K</kbd></button>
  </CourseList>;
}

const names=["A","B","C"];
const center=i=>134+i*272;
const hit=p=>names.findIndex((_,i)=>Math.hypot(center(i)-p.x,p.y-138)<72);
const nodes=[12,27,34];
export function GuideMap({after,send}){
  const ref=useRef(null);
  const [cursor,move]=useState(null);
  const [step,setStep]=useState(-1);
  const route=after?[0,2]:[0,1,2];
  const active=route[step];
  useEffect(()=>{
    send("drawn");
    const onKey=keyboard(type=>{
      if(type==="cancel"){move(null);setStep(-1)}else send(type);
    });
    document.addEventListener("keydown",onKey);
    return ()=>document.removeEventListener("keydown",onKey);
  },[]);
  useEffect(()=>{setStep(-1);move(null)},[after]);
  useEffect(()=>{
    if(step<0)return;
    const timer=setTimeout(()=>setStep(step<route.length-1?step+1:-1),860);
    return ()=>clearTimeout(timer);
  },[step,after]);
  function position(e){
    return new DOMPoint(e.clientX,e.clientY).matrixTransform(ref.current.getScreenCTM().inverse());
  }
  function start(e){
    if(e.button!==0||!e.isPrimary||hit(position(e))!==0)return;
    e.currentTarget.setPointerCapture(e.pointerId);
    setStep(-1);move(position(e));
  }
  function drop(e){
    if(!cursor||!e.isPrimary)return;
    move(null);
    const target=hit(position(e));
    if(target===1||target===2){
      send(target===1?"before":"after");
      toast.success(target===1?"A 已重新指向 B":"A 已指向 C，链表跳过了 B",{duration:1800});
    }else toast.info("将连线拖到 B 或 C 的节点内。",{duration:1800});
  }
  return <div className="demo-map desk-app">
    <div className="map-stats" aria-live="polite"><Route size={16}/>可达节点 <b><Count value={route.length}/></b> / 3</div>
    <div className="map-tools">
      <Tool hint={step>=0?"停止演示":"从 head 逐个访问节点"} onClick={()=>setStep(step>=0?-1:0)}>
        {step>=0?<Pause size={14}/>:<Play size={14}/>}{step>=0?"停止":"演示路径"}</Tool>
      <Tool hint="恢复原始连线" onClick={()=>{move(null);setStep(-1);send("before")}}><RotateCcw size={15}/></Tool>
    </div>
    <svg ref={ref} viewBox="0 0 844 244" className="map-board" aria-label={after?"A 直接连到 C，B 不可达":"A 经过 B 到达 C"}
      onPointerDown={start} onPointerMove={e=>{if(cursor&&e.isPrimary)move(position(e))}}
      onPointerUp={drop} onPointerCancel={()=>move(null)} onLostPointerCapture={()=>move(null)}>
      <defs>
        <linearGradient id="live-node" x1="0" x2="0.8" y1="0" y2="1">
          <stop stopColor="#1e5447"/><stop offset="1" stopColor="#18342e"/>
        </linearGradient>
        <linearGradient id="node" x1="0" x2="0.8" y1="0" y2="1">
          <stop stopColor="#303d46"/><stop offset="1" stopColor="#222a32"/>
        </linearGradient>
      </defs>
      <g className="links" strokeWidth="2.3" fill="none">
        {!after&&<path stroke="#63eab9" d="M187 138H346"/>}
        {!after&&<path fill="#63eab9" d="M343 132l12 6-12 6z"/>}
        <g opacity={after ? 0.35 : 1}>
          <path stroke="#63eab9" d="M459 138H618"/>
          <path fill="#63eab9" d="M615 132l12 6-12 6z"/>
        </g>
        <g opacity={cursor ? 0.24 : 1} style={{color:after?"#6cebbd":"#ffc57e"}}>
          <path d="M187 138C225 15 678 1 678 78" stroke="currentColor" strokeDasharray={after?null:"6 6"}/>
          <path d="M672 75h12l-6 11z" fill="currentColor"/>
          <rect x="370" y="15" width="126" height="31" rx="8" fill={after?"#163e32":"#453626"}/>
          <text x="433" y="35" fill="currentColor" fontSize="16">A.next = C</text>
        </g>
      </g>
      {nodes.map((value,i)=>{
        const lit=active===i||cursor&&hit(cursor)===i;
        const dim=after&&i===1&&!lit;
        const focus=step<0?i===0||after&&!dim:active===i;
        const color=lit?"#ffe19f":focus?"#65eaba":"#9dafbd";
        return <g key={i} transform={"translate("+center(i)+",138)"} className={i===0?"map-grab":""} opacity={dim ? 0.47 : 1}>
          <circle r="58" fill={color} opacity={lit ? .28 : focus ? .11 : .065}/>
          <circle r="50" fill={focus?"url(#live-node)":"url(#node)"}
            stroke={lit||focus?color:"#556a73"} strokeWidth={lit?3:2} strokeDasharray={dim?"5 5":null}/>
          <text x="0" y="12" fontSize="38" fill="#f0faf7" fontWeight="600">{value}</text>
          {i<2&&<><circle cx="51" r="12" fill={color} opacity=".18"/><circle cx="51" r="6.5" fill={color}/></>}
          {i===2?<g><path d="M50 0H100M100 -8V8" stroke={color} strokeWidth="2"/><text x="100" y="27" fontSize="16" fill={color}>null</text></g>:
            (i===1||!after)&&<text x="136" y="-11" fontSize="15" fill={color}>next</text>}
          <text x="0" y="83" fontSize="18" fill={color} fontWeight="bold">{(i===0?"head · ":"")+names[i]}</text>
        </g>
      })}
      {cursor&&<path d={"M185 138 Q "+cursor.x+" 65 "+cursor.x+" "+cursor.y} stroke="#ffc57e" strokeWidth="3" fill="none"/>}
    </svg>
    <Notices compact/>
  </div>
}
