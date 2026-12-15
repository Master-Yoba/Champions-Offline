using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using MarvelChampions.Local.Engine;
namespace MarvelChampions.Local.Compatibility;

public sealed record SavedGame(string GameId,string Owner,SessionCheckpoint Session);
public sealed record SaveEnvelope(int Version,string Sha256,string Payload);

// One writer per data directory. The last valid generation remains alongside each replacement.
// By default an unloadable save stops startup; with quarantine (the playtest server) it is moved
// to incompatible/ untouched and the other saves load.
public sealed class LocalSaveStore : IDisposable
{
    private readonly string directory;
    private readonly FileStream writer;
    private readonly bool quarantine;
    private static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web){WriteIndented=true};
    public LocalSaveStore(string directory,bool quarantine=false){this.quarantine=quarantine;this.directory=Path.GetFullPath(directory);Directory.CreateDirectory(this.directory);writer=new(Path.Combine(this.directory,"writer.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}
    private string PathFor(string id){if(!Guid.TryParseExact(id,"D",out _))throw new InvalidDataException("Invalid save game identity");return Path.Combine(directory,id+".json");}
    private static string Hash(string value)=>Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    private static SavedGame Decode(string path)
    {
        var envelope=JsonSerializer.Deserialize<SaveEnvelope>(File.ReadAllText(path),Json)??throw new InvalidDataException("Empty save");
        if(envelope.Version!=1)throw new NotSupportedException("Unsupported local save version in "+path);
        if(envelope.Payload is null||Hash(envelope.Payload)!=envelope.Sha256)throw new InvalidDataException("Save checksum mismatch");
        var save=JsonSerializer.Deserialize<SavedGame>(envelope.Payload,Json)??throw new InvalidDataException("Missing save payload");
        if(string.IsNullOrWhiteSpace(save.Owner)||save.Session is null||save.Session.Undo is null)throw new InvalidDataException("Missing save ownership/history");
        return save;
    }
    public IReadOnlyList<SavedGame> Load(Action<SavedGame>? validate=null)
    {
        var games=new List<SavedGame>();
        foreach(var path in Directory.GetFiles(directory,"*.json").Order()){
            // Profile stores share this directory. Only game IDs use the save envelope.
            if(!Guid.TryParseExact(Path.GetFileNameWithoutExtension(path),"D",out _))continue;
            try{games.Add(LoadOne(path,validate));}
            catch(Exception error)when(quarantine&&error is JsonException or InvalidDataException or NotSupportedException){
                var target=Path.Combine(directory,"incompatible");Directory.CreateDirectory(target);var stamp="."+DateTime.UtcNow.Ticks;
                foreach(var file in new[]{path,path+".bak"})if(File.Exists(file))File.Move(file,Path.Combine(target,Path.GetFileName(file)+stamp));
                Console.Error.WriteLine($"Moved unloadable save to {target}: {Path.GetFileName(path)} ({error.Message})");
            }
        }
        return games;
    }
    private SavedGame LoadOne(string path,Action<SavedGame>? validate)
    {
        SavedGame save;
        try{save=Decode(path);}
        catch(Exception error)when(error is JsonException or InvalidDataException){
            if(!File.Exists(path+".bak"))throw new InvalidDataException("Unreadable local save: "+path,error);
            save=Decode(path+".bak");validate?.Invoke(save);
            File.Copy(path,path+".corrupt-"+DateTime.UtcNow.Ticks,false);
            // Recover only validated bytes; leave the valid backup intact.
            ReplaceBytes(path,File.ReadAllBytes(path+".bak"),backup:false);
            Console.Error.WriteLine("Recovered previous saved revision: "+path);
        }
        if(PathFor(save.GameId)!=path)throw new InvalidDataException("Save filename/identity mismatch: "+path);
        validate?.Invoke(save);return save;
    }
    public Task WriteAsync(SavedGame save)
    {
        var payload=JsonSerializer.Serialize(save,Json);var bytes=JsonSerializer.SerializeToUtf8Bytes(new SaveEnvelope(1,Hash(payload),payload),Json);
        ReplaceBytes(PathFor(save.GameId),bytes,backup:true);return Task.CompletedTask;
    }
    private static void ReplaceBytes(string path,byte[] bytes,bool backup)
    {
        var temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            using(var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){stream.Write(bytes);stream.Flush(flushToDisk:true);}
            if(File.Exists(path)&&backup)File.Replace(temp,path,path+".bak");else File.Move(temp,path,overwrite:true);
        }finally{if(File.Exists(temp))File.Delete(temp);}
    }
    public void Dispose()=>writer.Dispose();
}
