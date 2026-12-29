#pragma warning disable
using TidesRuntime;
using static TidesRuntime.G;
namespace Tides
{
public sealed class GameUpdateKey : RefCounted
{
	// Public key for signed Windows releases. The private key stays in Windows CNG.
	public static readonly Var PEM="-----BEGIN PUBLIC KEY-----\nMIIBojANBgkqhkiG9w0BAQEFAAOCAY8AMIIBigKCAYEAoFGj9qH4+vWBXExnWejD\nYwcO/G6WDy+bPADg04M6PlkCPWHGjHTglcKj/GPDYv4FwGNJJGQ3njKp1KRwsQs1\nfBMUf1mmI32LR3dHKtCkZUfyCsBIG1ID3WbmsfNS6pUiYcWT99RBgXEnVUskVj6f\nHtYhNdvL4yaolNAi1aAAuU7FitMrWAu7zmxGtgGsqtmiMb1yQrBo24xz/EXmbsUL\nBsQJHUJXzDw6lxACQALk8QkN7gM4YxV70cTxklqApccVrpIGFNulFHG/qWQAMGkh\n7aZQ0/ilguH9quPhkBGtMIej06FAT7czxOnKgMaDtm/0G/8nis4AaWMhXzqkShZk\n/FWiINpMyhY4PLSX+TS7BwjuzUU0qwIhuDmMfn0e2id042mROVrMuC4UHesZX7AP\nGW2W2cjwF17CW46tajpkumPZrMvTuj/Th0+pE+Mng5X38skqJnvB9XFx2KrzuD8e\nI/7r/n1EEXkANBJJnl52o8juHeld//lmDxb7ogrs967JAgMBAAE=\n-----END PUBLIC KEY-----\n";

	public GameUpdateKey()
	{
	}
	public static GameUpdateKey New()=>new GameUpdateKey();
}
}
