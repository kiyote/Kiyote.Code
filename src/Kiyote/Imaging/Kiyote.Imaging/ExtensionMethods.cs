using System.IO.Abstractions;
using Kiyote.Imaging.Gif;
using Kiyote.Imaging.Png;
using Microsoft.Extensions.DependencyInjection;

namespace Kiyote.Imaging;

public static class ExtensionMethods {

	public static IServiceCollection AddPngImaging(
		this IServiceCollection services
	) {
		ArgumentNullException.ThrowIfNull( services );

		return services
			.AddSingleton<IFileSystem, FileSystem>()
			.AddSingleton<IImageWriter, PngWriter>()
			.AddSingleton<IAnimationWriter, APngWriter>();
	}

	public static IServiceCollection AddGifImaging(
		this IServiceCollection services
	) {
		ArgumentNullException.ThrowIfNull( services );

		return services
			.AddSingleton<IFileSystem, FileSystem>()
			.AddSingleton<IImageWriter, GifImageWriter>()
			.AddSingleton<IAnimationWriter, GifAnimationWriter>();
	}
}
