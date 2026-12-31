import React,{useMemo,useRef,useState} from "react";
import {Command,useCommandState} from "cmdk";
import {Search,SearchX,CornerDownLeft,X} from "lucide-react";
import {Count} from "./common.jsx";
import {courseSearch,fold} from "./plan.mjs";
import "./search.css";

export function SearchKeys({action}){
  const page=useCommandState(s=>s.value);
  return <div className="keys">
    <span><kbd>↑</kbd><kbd>↓</kbd>选择</span>
    {page&&<span><kbd>Enter</kbd>{action(Number(page))}</span>}
    <span><kbd>Esc</kbd>返回</span>
  </div>;
}

function Highlight({text,query}){
  if(!query)return text;
  const normalized=text.normalize("NFKC");
  const i=normalized.toLowerCase().indexOf(query);
  if(i<0)return text;
  return <>{normalized.slice(0,i)}<mark>{normalized.slice(i,i+query.length)}</mark>{normalized.slice(i+query.length)}</>;
}

// Surface the matching line if the title and chapter alone cannot explain a hit.
function LessonLabel({lesson,query}){
  const {title,chapter,page,keywords,body}=lesson;
  let detail=chapter;
  if(query&&!fold(title+" "+chapter+" P"+page).includes(query)){
    const source=[keywords,body].find(t=>fold(t).includes(query));
    if(source){
      const i=source.toLowerCase().indexOf(query);
      const start=Math.max(0,i-8,source.lastIndexOf("\n",i)+1);
      detail=(start>0&&source[start-1]!=="\n"?"…":"")+source.slice(start).split("\n",1)[0];
    }
  }
  return <>
    <span className="page">P{page}</span>
    <span className="result"><b title={title}><Highlight text={title} query={query}/></b>
      <small title={detail}><Highlight text={detail} query={query}/></small></span>
  </>;
}

export function CourseList({lessons,label,actions,onSelect,children}){
  const search=useMemo(()=>courseSearch(lessons),[lessons]);
  const input=useRef(null);
  const list=useRef(null);
  const [text,setText]=useState("");
  const [cursor,setCursor]=useState("");
  const query=fold(text);
  const results=useMemo(()=>search(query),[search,query]);
  const change=value=>{
    setText(value);setCursor("");
    if(list.current)list.current.scrollTop=0;
  };
  const fill=value=>{change(value);input.current?.focus()};
  const selected=cursor||String(results[0]?.page??"");
  return <Command label={label} loop className="course-search" shouldFilter={false}
    value={selected} onValueChange={setCursor}
    onKeyDownCapture={e=>{if(e.key==="Enter"&&e.target.closest("button"))e.stopPropagation()}}>
    <div className="query">
      <Search size={19}/>
      <Command.Input autoFocus ref={input} value={text} onValueChange={change} placeholder="搜索讲义、正文、算法或 P 编号"/>
      {text&&<button type="button" aria-label="清空搜索" onClick={()=>fill("")}><X size={15}/></button>}
      <span className="found" role="status"><Count value={results.length}/> 节</span>
    </div>
    <Command.List ref={list}>
      <Command.Empty>
        <SearchX size={25}/><strong>没有匹配的讲义</strong>
        <span>换个关键词试试</span>
        <div>{["折半","链表","P74"].map(term=><button key={term} onClick={()=>fill(term)}>{term}</button>)}</div>
      </Command.Empty>
      {results.map(lesson=><Command.Item key={lesson.page} value={String(lesson.page)} onSelect={()=>onSelect(lesson.page)}>
        <LessonLabel lesson={lesson} query={query}/>
        {actions?actions(lesson.page):<CornerDownLeft size={16}/>}
      </Command.Item>)}
    </Command.List>
    <footer>{children}</footer>
  </Command>;
}
