using System;

namespace Shitie
{
    public partial class MainForm
    {
        private readonly ClipboardReader reader = new ClipboardReader();
        private bool reading;
        private void CaptureNow()
        {
            if (paused || exiting || restoring) { retry.Stop(); return; }
            if (reading) return;
            uint sequence = Native.GetClipboardSequenceNumber();
            if (sequence == ignoredSequence || sequence == lastSequence) { retry.Stop(); return; }
            reading = true; retry.Stop(); SetStatus("正在读取新复制的内容…"); reader.Read(Handle);
        }
        private void CaptureCompleted(ClipboardReadResult result)
        {
            reading = false;
            if (exiting || paused || restoring) return;
            if (result.Error != null)
            {
                if (++attempts <= 12) { retry.Start(); if (attempts == 1) SetStatus("剪贴板正忙，正在后台重新读取…"); }
                else SetStatus("本次读取失败：" + result.Error.Message);
                return;
            }
            if (result.Changed) { retry.Start(); return; }
            lastSequence = result.Sequence; attempts = 0;
            ClipSnapshot snapshot = result.Snapshot;
            if (snapshot != null && result.Sequence != ignoredSequence)
            {
                if (snapshot.Entry.Kind != "文件" && snapshot.Entry.Fingerprint == lastFingerprint) SetStatus("这条内容已保存，无需重复保存");
                else if (!queue.Add(snapshot)) { lastFingerprint = null; SetStatus("保存队列已满，本条未保存；请稍后重新复制"); }
                else { lastFingerprint = snapshot.Entry.Fingerprint; SetStatus(snapshot.Entry.Kind == "文件" ? "正在后台保存文件副本…" : "正在保存新内容…"); }
            }
            uint latest = Native.GetClipboardSequenceNumber();
            if (latest != ignoredSequence && latest != lastSequence) CaptureNow();
        }
    }
}
