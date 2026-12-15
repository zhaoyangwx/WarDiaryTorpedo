using System.Buffers.Binary;

namespace Torpedo.Core;

public sealed partial class Simulation
{
    // a.e()/a.f(): RecordStore "game", record 1, is a 14-byte career
    // payload. The last two bytes are reserved; it never held a battle scene.
    public void ImportLegacyCareer(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        if (bytes.Length != 14 || bytes[1] > 14 || bytes[10] > 3 || bytes[11] > 1 || bytes.Skip(6).Take(4).Any(v => v > 3))
            throw new InvalidDataException("需要原版 game/记录1 的 14 字节导出数据，不是模拟器私有 RMS 容器。");
        int score = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(2, 4));
        if (score < 0) throw new InvalidDataException("原版累计评分无效。");
        int stage = bytes[1]; bool manual = bytes[11] == 1;
        State.Career = new() { TotalScore = score, Rank = bytes[10], UnlockedBoat = Math.Max(0, bytes[10] - 1), Stage = stage,
            Finished = stage == 14, Medals = bytes.Skip(6).Take(4).Select(v => (int)v).ToArray() };
        State.Career.CompletedMissions = Enumerable.Range(3, Math.Min(13, Math.Max(0, stage - 1))).ToList();
        Start(stage == 0 ? manual ? 1 : 2 : Math.Min(15, stage + 2), manual);
        SelectBoatProfile("original-" + State.Career.UnlockedBoat);
        if (stage == 14) { State.Completed = true; State.ObjectiveComplete = true; }
        Tell("已导入原版生涯数据；原版存档不包含战斗现场。");
    }
    public void ExportLegacyCareer(string path)
    {
        var bytes = new byte[14];
        bytes[1] = (byte)(State.Career.Finished ? 14 : State.Career.Stage);
        BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(2, 4), (int)Math.Clamp(State.Career.TotalScore, 0, int.MaxValue));
        for (int i = 0; i < 4; i++) bytes[6 + i] = (byte)Math.Clamp(State.Career.Medals[i], 0, 3);
        bytes[10] = (byte)Math.Clamp(State.Career.Rank, 0, 3); bytes[11] = (byte)(State.Realistic ? 1 : 0);
        File.WriteAllBytes(path, bytes);
    }
}
