using PoeHelper.Application.Ports;

namespace PoeHelper.Infrastructure.Storage;

public sealed class JsonFarmPresetStore(string path) : IFarmPresetStore
{
    public string SharePrefix => FarmPresetStore.SharePrefix;

    public List<FarmPreset> Load() => FarmPresetStore.Load(path);

    public void Save(IEnumerable<FarmPreset> presets) => FarmPresetStore.Save(path, presets);

    public string Export(FarmPreset preset) => FarmPresetStore.Export(preset);

    public FarmPreset? Import(string text) => FarmPresetStore.Import(text);

    public FarmPreset Clone(FarmPreset preset) => FarmPresetStore.Clone(preset);
}
