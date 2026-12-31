import React,{useEffect,useMemo,useState,useRef} from "react";
import {createRoot} from "react-dom/client";
import {toast} from "sonner";
import {OTPInput,REGEXP_ONLY_DIGITS} from "input-otp";
import {useDropzone} from "react-dropzone";
import {DayPicker} from "react-day-picker";
import {zhCN} from "date-fns/locale";
import {DndContext,closestCenter,PointerSensor,KeyboardSensor,useSensor,useSensors} from "@dnd-kit/core";
import {SortableContext,verticalListSortingStrategy,sortableKeyboardCoordinates,arrayMove,useSortable} from "@dnd-kit/sortable";
import {CSS} from "@dnd-kit/utilities";
import {BookOpen,CalendarDays,GripVertical,Check,ChevronRight,ChevronLeft,Plus,Download,Upload,Search,Trash2,X,CalendarCheck2,Undo2,ArrowUpRight,NotebookTabs,Clock3,FileCheck2,ShieldAlert} from "lucide-react";
import {Tool,Count,Notices} from "./common.jsx";
import {MAX_TASKS,dateKey,mergePlan,indexTasks} from "./plan.mjs";
import {CourseList,SearchKeys} from "./search.jsx";
import "react-day-picker/style.css";
import "./common.css";
import "./planner.css";
import {GuideMap,CourseLookup} from "./explore.jsx";

const bridge=window.chrome?.webview;
const send = (type, payload={}) => bridge?.postMessage({type,...payload});
const captions = new Intl.DateTimeFormat("zh-CN",{month:"long",day:"numeric",weekday:"short"});
const localDate = key=>new Date(key+"T12:00:00");
const root = createRoot(document.getElementById("root"));
const firstMonth=new Date(1900,0,1), lastMonth=new Date(2199,11,1);
const defaultCode=()=>String(1000+Math.floor(Math.random()*9000));

function Dialog({title,onClose,children,kind=""}){
  const ref=useRef(null);
  useEffect(()=>{
    ref.current.showModal();
    ref.current.querySelector("input")?.focus();
  },[]);
  return <dialog className={kind} aria-label={title} ref={ref} onCancel={e=>{e.preventDefault();onClose()}}
    onClick={e=>{if(e.target===ref.current)onClose()}}>
    <div className="modal-body"><div className="modal-head"><h2>{title}</h2>
      <button className="square" aria-label="关闭" onClick={onClose}><X size={18}/></button>
    </div>{children}</div>
  </dialog>;
}

function ConfirmClear({onClose,count,onClear}){
  const [key]=useState(defaultCode);
  const [value,set]=useState("");
  return <Dialog title="清空全部复习计划" kind="confirm" onClose={onClose}>
    <p>将移除所有日期的 {count} 项安排。讲义、画布与已导出的备份会保留。</p>
    <div className="check-code"><ShieldAlert size={19}/>输入本机确认码 <b>{key}</b></div>
    <form onSubmit={e=>{e.preventDefault();if(value===key)onClear()}}>
      <OTPInput maxLength={4} autoComplete="off" inputMode="numeric" pattern={REGEXP_ONLY_DIGITS}
        pushPasswordManagerStrategy="none" value={value} onChange={set} aria-label="四位本机确认码"
        containerClassName="otp" render={({slots})=><>{slots.map((s,i)=>
          <span key={i} className={s.isActive?"active":""}>{s.char||"·"}</span>)}</>}/>
      <div className="hint" role="status">{value.length===4&&value!==key?"确认码不匹配，请重新输入。":"此操作无需短信或账号。"}</div>
      <div className="buttons"><button type="button" onClick={onClose}>取消</button>
        <button className="danger" disabled={value!==key}>确认清空</button></div>
    </form>
  </Dialog>;
}

function Task({item,lesson,toggle,remove,open,locked}){
  const {attributes,listeners,setNodeRef,transform,transition,isDragging}=useSortable({id:item.page,disabled:locked});
  return <li ref={setNodeRef} className={"task"+(item.done?" done":"")+(isDragging?" dragging":"")}
    style={{transform:CSS.Transform.toString(transform), transition}}>
    <button className="grip" {...attributes} {...listeners} disabled={locked} aria-label={"调整顺序 "+lesson.title}>
      <GripVertical size={16}/></button>
    <button className="tick" disabled={locked} aria-pressed={item.done}
      aria-label={(item.done?"取消完成 ":"标为完成 ")+lesson.title} onClick={toggle}>
      {item.done&&<Check size={14} strokeWidth={3}/>}</button>
    <button className="open-lesson" title={lesson.title} onClick={open}>
      <span>{lesson.title}</span><small>P{item.page}　{lesson.chapter}</small></button>
    <Tool className="square subtract" hint="移出当日计划" disabled={locked} onClick={remove}><X size={16}/></Tool>
    <Tool className="square" hint="打开原讲义" onClick={open}><ArrowUpRight size={18}/></Tool>
  </li>
}

function Planner({init}){
  const [tasks,setTasks]=useState(init.tasks);
  const [selected,select]=useState(()=>new Date());
  const [month,setMonth]=useState(selected);
  const [modal,setModal]=useState("");
  const [undo,setUndo]=useState(null);
  const [saving,setSaving]=useState(false);
  const [pendingFile,setFile]=useState(null);
  const inflight=useRef(null);
  const lessons=useMemo(()=>new Map(init.lessons.map(x=>[x.page,x])),[init]);
  const date=dateKey(selected), today=dateKey(new Date());
  const {days,dates,count,pendingDays,modifiers}=useMemo(()=>indexTasks(tasks),[tasks]);
  const daily=days.get(date)??[];
  const done=daily.filter(t=>t.done).length;
  const locked=saving||!!init.warning;
  const dayPages=useMemo(()=>new Set(days.get(date)?.map(t=>t.page)),[days,date]);
  const isIn=page=>dayPages.has(page);
  const sensors=useSensors(useSensor(PointerSensor,{activationConstraint:{distance:5}}),useSensor(KeyboardSensor,{coordinateGetter:sortableKeyboardCoordinates}));
  const focusDate=d=>{if(d){select(d);setMonth(d)}};
  const jump=page=>{if(!inflight.current)send("open",{page})};
  const close=()=>setModal("");
  const prevDate=dates.findLast(d=>d<date),nextDate=dates.find(d=>d>date);
  const picked=lessons.get(init.current);

  useEffect(()=>{
    function receive({data}){
      if(data.type==="notice"){toast.success(data.message);return}
      const change=inflight.current;
      if(data.type==="error"){toast.error(data.message)}
      else if(data.type==="saved"&&change){
        setTasks(change.next);setUndo(change.undo);
        if(change.message)toast.success(change.message);
      }else return;
      inflight.current=null;setSaving(false);
    }
    bridge?.addEventListener("message",receive);
    return ()=>bridge?.removeEventListener("message",receive);
  },[]);
  useEffect(()=>{
    function key(e){
      if(e.isComposing||e.defaultPrevented||modal)return;
      if(e.key==="Escape"&&!e.target.closest(".grip")){e.preventDefault();send("close")}
      if(e.ctrlKey&&e.key.toLowerCase()==="k"){e.preventDefault();setModal("search")}
      if(e.ctrlKey&&e.key.toLowerCase()==="z"&&undo){e.preventDefault();revert()}
    }
    window.addEventListener("keydown",key);
    return ()=>window.removeEventListener("keydown",key);
  });
  const commit=(next,message,isUndo=false)=>{
    if(inflight.current||locked)return;
    if(next.length>MAX_TASKS){toast.error("复习计划已达 2000 项上限。");return}
    inflight.current={next,message,undo:isUndo?null:tasks};
    setSaving(true);send("save",{tasks:next});
  };
  const revert=()=>undo&&commit(undo,"已撤销上一步",true);
  function add(page){
    if(locked||isIn(page))return;
    close();commit([...tasks,{page,date,done:false}],"已加入 "+captions.format(selected)+" 的计划");
  }
  function order({active,over}){
    if(!over||active.id===over.id)return;
    const byId=id=>daily.findIndex(t=>t.page===id);
    const sorted=arrayMove(daily,byId(active.id),byId(over.id));
    let i=0;commit(tasks.map(t=>t.date===date?sorted[i++]:t),"已保存复习顺序");
  }
  const drop=useDropzone({multiple:false,accept:{"application/json":[".json"]},maxSize:512000,disabled:locked,
    onDropRejected:()=>toast.error("请选择一份小于 500 KB 的 JSON 计划文件。"),
    onDropAccepted:async files=>{
      try{
        const file=JSON.parse(await files[0].text());
        const next=mergePlan(tasks,file,lessons);
        if(next.length===tasks.length){toast.info("当前计划已包含文件中的全部内容。");return}
        setFile({file,added:next.length-tasks.length});
        setModal("import");
      }catch(error){toast.error(error instanceof SyntaxError?"文件不是有效的 JSON 计划。":error.message)}
    }});
  const caption=date===today?"今天":date<today?"回顾":"计划";
  const datesLeft=dates.filter(d=>d<today&&pendingDays.has(d));
  const suggestions=[...new Set([init.current,12,74,94,21])].filter(id=>lessons.has(id)&&id!==1).slice(0,3);

  return <div className="desk-app">
    <div className="top">
      <div><h1>复习计划</h1><p>{init.warning||"按天安排讲义，打开原文复习，学完后勾选完成。"}</p></div>
      <div className="buttons">
        <Tool className="square" hint="撤销上一步 · Ctrl+Z" onClick={revert} disabled={!undo||locked}><Undo2 size={17}/></Tool>
        <button className="primary" onClick={()=>setModal("search")}><Search size={17}/>查找讲义<kbd>Ctrl K</kbd></button>
      </div>
    </div>
    <div className="split">
      <aside>
        <section className="calendar">
          <DayPicker mode="single" locale={zhCN} weekStartsOn={1} selected={selected} onSelect={focusDate}
            startMonth={firstMonth} endMonth={lastMonth} fixedWeeks showOutsideDays required
            month={month} onMonthChange={setMonth} modifiers={modifiers} modifiersClassNames={{planned:"planned",complete:"finished"}}
            labels={{labelNext:()=>"下个月",labelPrevious:()=>"上个月",labelDayButton:(d)=>dateKey(d)}}/>
          <div className="legend"><span>待复习</span><span>已完成</span>
            <button onClick={()=>focusDate(new Date())}>回到今天</button></div>
        </section>
        <section className="backup">
          <div><b>计划备份</b><small>{saving?"保存中…":init.warning?"只读":"仅保存在本机"}</small></div>
          <div className="buttons">
            <div {...drop.getRootProps({className:"upload"+(drop.isDragActive?" over":""),role:"button","aria-label":"导入 JSON 计划"})}>
              <input {...drop.getInputProps()}/><Upload size={15}/>导入或拖入</div>
            <button className="plain" disabled={!tasks.length||saving} onClick={()=>send("export")}><Download size={15}/>导出</button>
            <Tool className="square" hint="清空全部计划" disabled={!tasks.length||locked} onClick={()=>setModal("clear")}><Trash2 size={16}/></Tool>
          </div>
        </section>
      </aside>
      <main>
        <section className="stats">
          <div className="today">
            <span><CalendarDays size={15}/>{caption}　{captions.format(selected)}</span>
            <div className="metric"><Count value={done}/><small>/ <Count value={daily.length}/> 项完成</small></div>
          </div>
          <div className="total"><CalendarCheck2 size={18}/><span>累计完成 <b><Count value={count}/></b> 项</span></div>
          <div className="track"><span style={{width:(daily.length?100*done/daily.length:0)+"%"}}/></div>
        </section>
        {datesLeft.length>0&&<button className="late" onClick={()=>focusDate(localDate(datesLeft[0]))}>
          <Clock3 size={15}/>之前有 {datesLeft.length} 天的任务尚未完成 <ChevronRight size={16}/></button>}
        <section className="schedule">
          <div className="rowhead"><h2>当日清单</h2>
            <Tool hint="上一个有计划的日期" className="square" disabled={!prevDate} onClick={()=>focusDate(localDate(prevDate))}><ChevronLeft size={16}/></Tool>
            <Tool hint="下一个有计划的日期" className="square" disabled={!nextDate} onClick={()=>focusDate(localDate(nextDate))}><ChevronRight size={16}/></Tool>
            <button className="add" disabled={locked} onClick={()=>setModal("search")}><Plus size={16}/>添加讲义</button>
          </div>
          {daily.length>0?<DndContext sensors={sensors} collisionDetection={closestCenter} onDragEnd={order}
            accessibility={{screenReaderInstructions:{draggable:"按空格开始排序，方向键移动，再按空格完成，Esc 取消。"}}}>
            <SortableContext items={daily.map(t=>t.page)} strategy={verticalListSortingStrategy}>
              <ul>{daily.map(t=><Task item={t} key={t.page} lesson={lessons.get(t.page)} locked={locked}
                toggle={()=>commit(tasks.map(x=>x===t?{...x,done:!x.done}:x),t.done?"已恢复为待复习":"已完成这一节")}
                remove={()=>commit(tasks.filter(x=>x!==t),"已移出清单，可按 Ctrl+Z 撤销")} open={()=>jump(t.page)}/>)}</ul>
            </SortableContext>
            <p className="hint footnote">{done===daily.length?"这一天的计划已经完成。":"拖动左侧手柄调整顺序，点击标题打开讲义。"}</p>
          </DndContext>:<div className="empty">
            <div className="empty-line"><NotebookTabs size={19}/><span>还没有安排，试试从这几节开始</span></div>
            {suggestions.map(id=><div className="suggestion" key={id}>
              <button className="open-lesson" onClick={()=>jump(id)}><span>{lessons.get(id).title}</span>
                <small>P{id}　{lessons.get(id).chapter}</small></button>
              <Tool hint={"添加 P"+id} disabled={locked} className="square" onClick={()=>add(id)}><Plus size={17}/></Tool></div>)}
          </div>}
        </section>
        {picked&&<div className="current"><BookOpen size={16}/><span>当前讲义　P{picked.page}　{picked.title}</span>
          <button disabled={isIn(init.current)||locked} onClick={()=>add(init.current)}>{isIn(init.current)?"已添加":"加入当日"}</button></div>}
      </main>
    </div>
    {modal==="search"&&<Dialog title="查找讲义" kind="search" onClose={close}>
      <CourseList lessons={init.lessons} label="全部讲义"
        onSelect={page=>!locked&&!isIn(page)?add(page):jump(page)}
        actions={page=><>
          <button type="button" className="plain" aria-label={"打开 P"+page}
            onClick={e=>{e.stopPropagation();jump(page)}}>打开<ArrowUpRight size={14}/></button>
          <span className={"tag"+(isIn(page)?" included":"")}>{isIn(page)?<><Check size={14}/>已加入</>:locked?"只读":<><Plus size={14}/>加入</>}</span>
        </>}>
        <SearchKeys action={page=>locked||isIn(page)?"打开":"加入 "+captions.format(selected)}/>
      </CourseList>
    </Dialog>}
    {modal==="clear"&&<ConfirmClear count={tasks.length} onClose={close} onClear={()=>{close();commit([],"已清空计划，可按 Ctrl+Z 撤销")}}/>}
    {modal==="import"&&<Dialog title="合并复习计划" kind="confirm" onClose={close}>
      <p>将新增 {pendingFile.added} 项安排。同一天的重复课程会保留本机进度和排序。</p>
      <div className="buttons"><button onClick={close}>取消</button><button className="primary" onClick={()=>{
        close();try{commit(mergePlan(tasks,pendingFile.file,lessons),"已合并复习计划")}catch(e){toast.error(e.message)}
      }}><FileCheck2 size={16}/>确认合并</button></div>
    </Dialog>}
    <Notices/>
  </div>;
}

bridge?.addEventListener("message",e=>{
  if(e.data.type==="init")root.render(<Planner init={e.data}/>);
  if(e.data.type==="map")root.render(<GuideMap after={e.data.after} send={send}/>);
  if(e.data.type==="lookup")root.render(<CourseLookup index={e.data.lessons} send={send}/>);
});
if(bridge)send("ready");
else root.render(<p>请从结构手记左侧的「复习计划」打开此页。</p>);
