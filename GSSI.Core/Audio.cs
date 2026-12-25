using System;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace GSSI.Core;

public static class Audio
{
	private static readonly BlockingCollection<string> queue = new BlockingCollection<string>();

	private static Thread thread;

	private static int errorsLogged;

	[DllImport("winmm.dll", CharSet = CharSet.Unicode)]
	private static extern int mciSendString(string command, StringBuilder ret, int retLength, IntPtr callback);

	[DllImport("winmm.dll", CharSet = CharSet.Unicode)]
	private static extern bool mciGetErrorString(int error, StringBuilder buffer, int length);

	public static void Send(string command)
	{
		if (thread == null)
		{
			thread = new Thread(Run)
			{
				IsBackground = true,
				Name = "GSSI audio"
			};
			thread.SetApartmentState(ApartmentState.STA);
			thread.Start();
		}
		queue.Add(command);
	}

	private static void Run()
	{
		foreach (string item in queue.GetConsumingEnumerable())
		{
			int num = mciSendString(item, null, 0, IntPtr.Zero);
			if (num != 0 && !item.StartsWith("close ") && errorsLogged < 20)
			{
				errorsLogged++;
				StringBuilder stringBuilder = new StringBuilder(256);
				mciGetErrorString(num, stringBuilder, stringBuilder.Capacity);
				Log.Write($"Audio: \"{item}\" failed ({num}): {stringBuilder}");
			}
		}
	}
}
