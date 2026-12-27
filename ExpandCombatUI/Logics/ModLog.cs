using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TaleWorlds.Library;

namespace ExpandCombatUI;

/// <summary>
/// 模组异常日志：把被捕获的异常写到文档目录下的日志文件，并在游戏控制台输出一条错误。
/// 同一位置的同一条异常只记录一次，避免每帧出错时反复刷屏。
/// </summary>
internal static class ModLog
{
    /// <summary>
    /// 日志文件路径：当前用户“文档”目录下的 ExpandCombatUI_error.log。
    /// </summary>
    private static readonly string LogFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "ExpandCombatUI_error.log");

    /// <summary>
    /// 已记录过的异常键（位置 + 异常类型 + 消息），用于去重。
    /// </summary>
    private static readonly HashSet<string> RecordedKeys = new HashSet<string>();

    /// <summary>
    /// 去重集合的并发保护锁。
    /// </summary>
    private static readonly object RecordLock = new object();

    /// <summary>
    /// 记录一条异常：输出到游戏控制台，并追加写入日志文件。
    /// 同一位置、同一异常只记录一次；日志自身出错也静默，避免影响游戏。
    /// </summary>
    /// <param name="where">出错位置说明，如“UnitStatusMissionView.CreateUI”。</param>
    /// <param name="exception">捕获到的异常对象。</param>
    internal static void Error(string where, Exception exception)
    {
        try
        {
            string key = where + "|" + exception.GetType().FullName + "|" + exception.Message;
            lock (RecordLock)
            {
                if (!RecordedKeys.Add(key))
                {
                    return;
                }
            }
            string entry = "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + where
                + Environment.NewLine + exception.ToString() + Environment.NewLine;
            // 游戏控制台输出一条错误，带堆栈
            Debug.PrintError("[ExpandCombatUI] " + where + ": " + exception.Message, exception.StackTrace);
            // 追加写入日志文件
            File.AppendAllText(LogFilePath, entry, Encoding.UTF8);
        }
        catch (Exception)
        {
            // 日志本身失败时不再做任何处理，避免影响游戏运行
        }
    }
}
