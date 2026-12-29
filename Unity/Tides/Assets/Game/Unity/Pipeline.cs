using System.Collections.Generic;
using UnityEngine.Rendering;
using U = UnityEngine;

namespace Tides.View
{
/// <summary>Own small render pipeline. The painter knows what to draw; this only hands it the frame.</summary>
public sealed class TidesPipelineAsset : RenderPipelineAsset<TidesPipeline>
{
	protected override RenderPipeline CreatePipeline() => new TidesPipeline();
	public override string renderPipelineShaderTag => "TidesPipeline";
}
public sealed class TidesPipeline : RenderPipeline
{
	public TidesPipeline()
	{
		GraphicsSettings.useScriptableRenderPipelineBatching = true;
		GraphicsSettings.lightsUseLinearIntensity = true;
	}
	protected override void Render(ScriptableRenderContext context, List<U.Camera> cameras)
	{
		foreach (var c in cameras)
		{
			if (Painter.Main && c == Painter.Main && Bodies.At != null) { Bodies.At.painter.Frame(context, c); continue; }
			var cmd = CommandBufferPool.Get("Empty");
			cmd.SetRenderTarget(BuiltinRenderTextureType.CameraTarget);
			cmd.ClearRenderTarget(true, true, U.Color.black);
			context.ExecuteCommandBuffer(cmd);
			CommandBufferPool.Release(cmd);
			context.Submit();
		}
	}
}
}
