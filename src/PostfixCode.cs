using System;
using System.Collections.Generic;

public static class PostfixCode
{
    // Each marker is stored beside its statement and removed from the copyable source.
    private sealed class Listing
    {
        internal readonly string Text;
        internal readonly Dictionary<string, int> Lines = new Dictionary<string, int>();

        internal Listing(string markedSource)
        {
            const string marker = "  // @";
            string[] lines = markedSource.Replace("\r", "").Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                int at = lines[i].IndexOf(marker, StringComparison.Ordinal);
                if (at < 0) continue;
                Lines.Add(lines[i].Substring(at + marker.Length), i);
                lines[i] = lines[i].Substring(0, at);
            }
            Text = string.Join("\n", lines);
        }
    }

    private static readonly Listing C = new Listing(
@"#include <stdio.h>

int evaluate(const char *expression) {
    int stack[50];  // 题目保证表达式长度不超过 50
    int size = 0;  // @init
    int number = 0;

    for (int i = 0; expression[i] != '@'; ++i) {
        char ch = expression[i];
        if (ch >= '0' && ch <= '9') {
            number = number * 10 + (ch - '0');
        } else if (ch == '.') {
            int value = number;  // @read
            stack[size++] = value;  // @push
            number = 0;
        } else {
            int right = stack[--size];  // @popRight
            int left = stack[--size];  // @popLeft
            int result;
            if (ch == '+') result = left + right;  // @+
            else if (ch == '-') result = left - right;  // @-
            else if (ch == '*') result = left * right;  // @*
            else result = left / right;  // @/
            stack[size++] = result;  // @pushResult
        }
    }
    return stack[size - 1];  // @output
}

int main(void) {
    char expression[51];
    if (scanf(""%50s"", expression) != 1) return 1;
    printf(""%d\n"", evaluate(expression));
    return 0;
}");

    private static readonly Listing Cpp = new Listing(
@"#include <iostream>
#include <string>
#include <vector>
using namespace std;

int pop(vector<int>& stack) {
    int value = stack.back();
    stack.pop_back();
    return value;
}

int evaluate(const string& expression) {
    vector<int> stack;  // @init
    int number = 0;
    for (char ch : expression) {
        if (ch == '@') break;
        if (ch >= '0' && ch <= '9') {
            number = number * 10 + (ch - '0');
        } else if (ch == '.') {
            int value = number;  // @read
            stack.push_back(value);  // @push
            number = 0;
        } else {
            int right = pop(stack);  // @popRight
            int left = pop(stack);  // @popLeft
            int result;
            if (ch == '+') result = left + right;  // @+
            else if (ch == '-') result = left - right;  // @-
            else if (ch == '*') result = left * right;  // @*
            else result = left / right;  // @/
            stack.push_back(result);  // @pushResult
        }
    }
    return stack.back();  // @output
}

int main() {
    string expression;
    if (!(cin >> expression)) return 1;
    cout << evaluate(expression) << '\n';
    return 0;
}");

    private static readonly Listing Java = new Listing(
@"import java.util.ArrayDeque;
import java.util.Deque;
import java.util.Scanner;

public class Main {
    static int evaluate(String expression) {
        Deque<Integer> stack = new ArrayDeque<>();  // @init
        int number = 0;
        for (char ch : expression.toCharArray()) {
            if (ch == '@') break;
            if (ch >= '0' && ch <= '9') {
                number = number * 10 + (ch - '0');
            } else if (ch == '.') {
                int value = number;  // @read
                stack.push(value);  // @push
                number = 0;
            } else {
                int right = stack.pop();  // @popRight
                int left = stack.pop();  // @popLeft
                int result;
                if (ch == '+') result = left + right;  // @+
                else if (ch == '-') result = left - right;  // @-
                else if (ch == '*') result = left * right;  // @*
                else result = left / right;  // @/
                stack.push(result);  // @pushResult
            }
        }
        return stack.peek();  // @output
    }

    public static void main(String[] args) {
        Scanner input = new Scanner(System.in);
        System.out.println(evaluate(input.next()));
    }
}");

    private static Listing ForLanguage(string lang)
    {
        switch (lang)
        {
            case "C": return C;
            case "C++": return Cpp;
            case "Java": return Java;
            default: throw new ArgumentOutOfRangeException("lang", lang, "没有此语言的后缀表达式程序。");
        }
    }

    public static string Source(string lang)
    {
        return ForLanguage(lang).Text;
    }

    public static int Line(string lang, TraceFrame frame)
    {
        if (frame == null || frame.Action == null) return -1;
        string step = frame.Action == "calculate" ? frame.Token : frame.Action;
        int index;
        return step != null && ForLanguage(lang).Lines.TryGetValue(step, out index) ? index : -1;
    }
}
