using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
public sealed class DeskRenderer : ToolStripProfessionalRenderer {
    public DeskRenderer(){RoundedEdges=false;}
    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){e.Graphics.Clear(Look.Card);}
    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e){
        using(var p=new Pen(Look.Rule))e.Graphics.DrawLine(p,0,e.ToolStrip.Height-1,e.ToolStrip.Width,e.ToolStrip.Height-1);
    }
    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e){
        using(var p=new Pen(Look.RuleStrong))e.Graphics.DrawLine(p,3,10,3,e.Item.Height-10);
    }
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e){
        var b=e.Item as ToolStripButton;e.TextColor=!e.Item.Enabled?Look.Disabled:b!=null&&b.Checked?Look.Accent:b==null?Look.Muted:Look.Body;base.OnRenderItemText(e);
    }
    protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e){
        var btn=e.Item as ToolStripButton;
        var r=new RectangleF(0,0,e.Item.Width-1,e.Item.Height-1);if(r.Height<10||r.Width<10)return;
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        Color c=btn!=null&&btn.Checked?Look.Pale:e.Item.Selected?Look.Raised:!e.Item.Enabled?Look.Card:e.ToolStrip.AccessibleName=="画布工具"?Look.Card:Look.ControlFill;
        using(var path=Look.Round(r,10))using(var brush=new SolidBrush(c))e.Graphics.FillPath(brush,path);
    }
}
