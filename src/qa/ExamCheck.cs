using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web.Script.Serialization;

internal static class ExamCheck {
    const string Output = "exam-snippets";
    static readonly JavaScriptSerializer Json = new JavaScriptSerializer();

    static void Need(bool ok, string message) {
        if (!ok) throw new InvalidOperationException(message);
    }

    // Each case starts with a fresh built-in canvas. Prepare prerequisites
    // before taking the preview snapshot, not inside the code under test.
    static Command Example(Session s, string op) {
        switch (op) {
        case "makeNode": case "push": case "enqueue": case "insertSorted":
            return new Command(op, 20);
        case "appendValue": case "appendSort": return new Command(op, 52);
        case "connect": case "swapAt": return new Command(op, 0, 2);
        case "setHead": case "removeNode": case "eraseAt": case "eraseQueueAt":
        case "eraseSort": case "eraseSearch": case "removeVertex": case "eraseHeap":
            return new Command(op, 1);
        case "insertAfter":
            s.Act("makeNode", 20);
            return new Command(op, 0, s.m.Nodes.Count - 1);
        case "skipNext": case "breadthFirst": return new Command(op, 0);
        case "insertAt": return new Command(op, 1, 20);
        case "putKey": return new Command(op, 9);
        case "findKey": case "eraseSlot": case "eraseBst": return new Command(op, 2);
        case "insertKey": return new Command(op, 7);
        case "searchTree": return new Command(op, 6);
        case "addChild": return new Command(op, 5, 0, 5);
        case "cutBst": return new Command(op, 1, 2);
        case "rebuildBst": s.Act("eraseBst", 2); return new Command(op);
        case "heapPush": return new Command(op, 1);
        case "cutHeap": return new Command(op, 0, 1);
        case "rebuildHeap": s.Act("eraseHeap", 1); return new Command(op);
        case "setEdge": return new Command(op, 2, 4, 1);
        case "beginSearch": return new Command(op, 26);
        case "reverseList": case "pop": case "peek": case "dequeue": case "frontValue":
        case "heapPop": case "addVertex": case "bubbleStep": case "resetPass": case "binaryStep":
            return new Command(op);
        default: throw new InvalidOperationException("Missing exam fixture for " + op);
        }
    }

    static void CheckSnippet(ExamSnippet sample, string key) {
        Need(sample != null && sample.Types != null &&
             !string.IsNullOrWhiteSpace(sample.Title) && !string.IsNullOrWhiteSpace(sample.Note) &&
             !string.IsNullOrWhiteSpace(sample.Call) && !string.IsNullOrWhiteSpace(sample.Code),
             key + " incomplete example");
        Need(sample.Code.Contains("{") && sample.Code.Contains("}") && sample.Call.Contains("("),
             key + " placeholder instead of code");
    }

    static void CheckInsert(ExamSnippet sample) {
        Need(sample.Call == "ListInsert(L, 2, 20);", "index 1 must map to position 2");
        Need(sample.Types.Contains("SqList") && sample.Code.Contains("L.data[i - 1]"),
             "missing physical index mapping");
        Need(sample.Note.Contains("位序 2 对应下标 1") && sample.Note.Contains("48、34、27") &&
             sample.Note.Contains("表长 4 → 5") && sample.Note.Contains("移动 3 次"),
             "wrong shift order, shift count or length: " + sample.Note);
    }

    static void CheckOperation(Lesson lesson, string op, string key) {
        var s = new Session(lesson);
        Command cmd = Example(s, op);
        Model before = s.m;
        string state = Json.Serialize(before), history = Json.Serialize(s.actions);
        int pos = s.pos, selected = s.selected;
        CheckSnippet(ExamCode.For(s, op), key + " browse");
        var preview = ExamCode.Preview(s, cmd);
        CheckSnippet(preview, key + " preview");
        Need(preview.Stage=="操作预览", key + " unlabeled preview");
        Need(object.ReferenceEquals(s.m, before) && state == Json.Serialize(s.m) &&
             history == Json.Serialize(s.actions) && s.pos == pos && s.selected == selected,
             key + " preview mutated canvas or history");

        s.Act(cmd.name, cmd.args);
        var committed = ExamCode.For(s, cmd.name);
        CheckSnippet(committed, key + " commit");
        Need(committed.Stage=="本步结果", key + " still marked pending");
        Need(preview.Code == committed.Code && preview.Types == committed.Types,
             key + " preview and commit use different algorithms");
        if (op == "insertAt") {
            CheckInsert(preview);
            CheckInsert(committed);
            Need(s.m.count == 5 && s.m.values.Take(5).SequenceEqual(new[]{12,20,27,34,48}),
                 "array insert did not match the preview");
        }
        if (lesson.id == "array" && op == "eraseAt") {
            Need(committed.Call.Contains("ListDelete(L, 2, e)") && committed.Note.Contains("左移 2 个"),
                 "array deletion position or count");
        }
        if (op == "connect") Need(committed.Call == "LinkNext(A, C);", "pointer mapping");
        if (op == "pop") Need(committed.Note.Contains("e = 34"), "stack result");
        if (op == "dequeue") Need(committed.Note.Contains("e = 12"), "queue result");
        if (op == "binaryStep") Need(committed.Note.Contains("[5, 7]"), "search interval");

        // Independent translation units. Call presupposes classroom variables.
        File.WriteAllText(Path.Combine(Output, key + ".cpp"),
            committed.Types + "\n\n" + committed.Code + "\n", new UTF8Encoding(false));
    }

    static void CheckBoundaries(Lesson array) {
        var s = new Session(array);
        Need(ExamCode.Preview(s,new Command("insertAt",0,99)).Note.Contains("移动 4 次"), "front insert");
        Need(ExamCode.Preview(s,new Command("insertAt",4,99)).Note.Contains("移动 0 次"), "tail insert");
        Need(ExamCode.Preview(s,new Command("insertAt",5,99)).Note.Contains("位序应在"), "invalid position");
        for (int i=s.m.count; i<32; ++i) s.Act("appendValue", i);
        Need(ExamCode.Preview(s,new Command("insertAt",1,99)).Note.Contains("表已满"), "full array");
        Need(s.m.count==32, "full-table preview changed length");
    }

    static void CheckShiftHistory(Lesson array){
        var s=new Session(array);
        while(s.m.count>0)s.Act("eraseAt",0);
        foreach(int length in new[]{0,1,2,4,8,16,31}){
            while(s.m.count<length)s.Act("appendValue",s.m.count%3);
            for(int i=0;i<=length;i++){
                int[] initial=s.m.values.Take(length).ToArray();
                s.Act("insertAt",i,-9);
                var insert=CourseExample.ReviewArray(s);
                Need(insert.Steps.First().Shift.Slots.Take(length).SequenceEqual(initial),"insertion starting slots");
                Need(insert.Steps.Last().Shift.Slots.SequenceEqual(s.m.values.Take(length+1)),"insertion replay");
                Need(insert.Steps.Where(f=>f.Shift.Read>=0).Select(f=>f.Shift.Read)
                     .SequenceEqual(Enumerable.Range(i,length-i).Reverse()),"right-to-left assignment order");
                s.Act("eraseAt",i);
                var erase=CourseExample.ReviewArray(s);
                var last=erase.Steps.Last().Shift;
                Need(last.Length==length&&last.Slots.Take(length).SequenceEqual(initial),"deletion replay");
                Need(erase.Steps.Where(f=>f.Shift.Write>=0).Select(f=>f.Shift.Write)
                     .SequenceEqual(Enumerable.Range(i,length-i)),"left-to-right assignment order");
            }
        }
        s.Act("appendValue",-15);
        var append=CourseExample.ReviewArray(s);
        Need(append.Steps.Last().Shift.Length==32&&append.Steps.Last().Shift.Slots[31]==-15,"tail insertion replay");
    }

    static int Main() {
        try {
            var labs = Lesson.Load();
            Need(labs.Select(l=>l.id).Distinct().Count()==10, "expected 10 labs");
            Directory.CreateDirectory(Output);
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var lab in labs) foreach (var op in lab.ops) {
                string key = lab.id + "-" + op.name;
                Need(names.Add(key), "duplicate operation " + key);
                CheckOperation(lab, op.name, key);
            }
            Need(names.Count==49, "expected 49 operations, got " + names.Count);
            CheckBoundaries(labs.Single(l=>l.id=="array"));
            CheckShiftHistory(labs.Single(l=>l.id=="array"));
            Console.WriteLine("PASS 10 labs, 49 exam previews, commits, C++ sources and sequence boundaries");
            return 0;
        } catch (Exception e) {
            Console.Error.WriteLine(e);
            return 1;
        }
    }
}
