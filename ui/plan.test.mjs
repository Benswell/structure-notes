import test from "node:test";
import assert from "node:assert/strict";
import {courseSearch,indexTasks,dateKey,mergePlan} from "./plan.mjs";

const lessons=[
  {page:5, title:"算法的基本概念", chapter:"绪论", body:"折半查找的复杂度"},
  {page:12, title:"单链表的定义", chapter:"线性表"},
  {page:17, title:"循环链表", chapter:"线性表", keywords:"快慢指针定位环入口"},
  {page:74, title:"折半查找", chapter:"查找", body:"有序表"}
];
const search=courseSearch(lessons);
const ids=term=>search(term).map(x=>x.page);
test("exact title stays ahead of body hits when replacing a query",()=>{
  assert.deepEqual(ids(" Ｐ７４ "),[74]);
  assert.deepEqual(ids("折半查找"),[74,5]);
  assert.deepEqual(ids("不存在"),[]);
  assert.deepEqual(ids("折半查找"),[74,5]);
  assert.deepEqual(ids(""),[5,12,17,74]);
});
test("examples, two-word search and body text",()=>{
  assert.deepEqual(ids("快慢指针定位环入口"),[17]);
  assert.deepEqual(ids("线性表  定义"),[12]);
  assert.deepEqual(ids("有序表"),[74]);
});
test("date groups preserve manual order and mixed days stay pending",()=>{
  const tasks=[
    {date:"2027-01-02",page:74,done:true},
    {date:"2026-12-31",page:12,done:true},
    {date:"2027-01-02",page:5,done:false}
  ];
  const index=indexTasks(tasks);
  assert.equal(index.count,2);
  assert.deepEqual(index.dates,["2026-12-31","2027-01-02"]);
  assert.deepEqual(index.days.get("2027-01-02").map(t=>t.page),[74,5]);
  assert.deepEqual(index.modifiers.planned.map(dateKey),["2027-01-02"]);
  assert.deepEqual(index.modifiers.complete.map(dateKey),["2026-12-31"]);
});
test("import retains local progress and rejects impossible dates",()=>{
  const current=[{date:"2028-02-29",page:74,done:true}];
  const pages=new Set([74,12]);
  const incoming=[{...current[0],done:false},{...current[0],page:12}];
  const result=mergePlan(current,{version:1,tasks:incoming},pages);
  assert.equal(result[0].done,true);
  assert.equal(current.length,1);
  assert.equal(result.length,2);
  assert.throws(()=>mergePlan(current,{version:1,tasks:[{...current[0],date:"2027-02-29"}]},pages));
});
