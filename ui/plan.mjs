export const MAX_TASKS = 2000;

export function dateKey(value) {
  return [value.getFullYear(), String(value.getMonth()+1).padStart(2, "0"), String(value.getDate()).padStart(2, "0")].join("-");
}

export function mergePlan(current, file, lessonPages) {
  if (file?.version !== 1 || !Array.isArray(file.tasks) || file.tasks.length > MAX_TASKS)
    throw Error("请选择由结构手记导出的复习计划 JSON 文件。");
  const imported = new Set();
  const names = new Set(current.map(t=>t.date+"/"+t.page));
  const result = [...current];
  for (const task of file.tasks) {
    if (!task || typeof task.date !== "string" || !/^(19|20|21)\d\d-\d\d-\d\d$/.test(task.date) ||
        dateKey(new Date(task.date+"T12:00:00")) !== task.date ||
        !Number.isInteger(task.page) || !lessonPages.has(task.page) || typeof task.done !== "boolean")
      throw Error("文件中有无效日期或课程，未修改原计划。");
    const name=task.date+"/"+task.page;
    if(imported.has(name)) throw Error("同一天有重复课程，请检查导入文件。");
    imported.add(name);
    if (!names.has(name)) result.push({date:task.date,page:task.page,done:task.done});
  }
  if(result.length>MAX_TASKS) throw Error("合并后超过 2000 项，请先整理现有计划。");
  return result;
}

export const fold=text=>(text??"").normalize("NFKC").toLowerCase().trim();

// Rank the entire catalog, including rows not mounted for the previous query.
// Source order within each bucket is the original handbook order.
export function courseSearch(lessons) {
  const rows=lessons.map(row=>{
    const page=String(row.page),code="p"+page,title=fold(row.title);
    const scope=[title,fold(row.chapter),fold(row.keywords),code].join(" ");
    return {row,page,title,code,scope,body:fold(row.body)};
  });
  return raw=>{
    const query=fold(raw);
    if(!query)return lessons;
    const words=query.split(/\s+/);
    const groups=Array.from({length:6},()=>[]);
    for(const {row,page,title,code,scope,body} of rows){
      if(query===page||query===code)groups[0].push(row);
      else if(query===title)groups[1].push(row);
      else if(title.includes(query))groups[2].push(row);
      else if(code.startsWith(query))groups[3].push(row);
      else if(words.every(word=>scope.includes(word)))groups[4].push(row);
      else if(body.includes(query))groups[5].push(row);
    }
    return groups.flat();
  };
}

export function indexTasks(tasks){
  const days=new Map(),pendingDays=new Set();
  let count=0;
  for(const task of tasks){
    if(!days.has(task.date))days.set(task.date,[]);
    days.get(task.date).push(task);
    if(task.done)count++;
    else pendingDays.add(task.date);
  }
  const dates=[...days.keys()].sort();
  const modifiers={planned:[],complete:[]};
  for(const key of dates){
    const group=pendingDays.has(key)?modifiers.planned:modifiers.complete;
    group.push(new Date(key+"T12:00:00"));
  }
  return {days,dates,count,pendingDays,modifiers};
}
