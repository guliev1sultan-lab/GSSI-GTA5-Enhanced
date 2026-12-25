using GTA;
using GTA.Native;
using System.Collections.Generic;

namespace GssiPhone
{
    /// <summary>
    /// Collection of GssiPhone contacts.
    /// </summary>
    public class GssiPhoneContactCollection : List<GssiPhoneContact>
    {
        private bool _shouldDraw = true;

        // GSSI 13.12.2026 (владелец: в телефоне много пустых строк): наши контакты стояли с 40-го места,
        // а свои контакты игры занимают меньше — между ними пустые строки. При открытии «Контактов» узнаём,
        // сколько мест заняла игра (курсор вверх с первой строки перескакивает на последнюю), и ставим наши сразу следом.
        private bool _wasOpen;
        private int _openedAt;
        private bool _probed;
        private int _base = -1;

        private static void InputEvent(int handle, int dir)
        {
            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, handle, "SET_INPUT_EVENT");
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, dir);
            Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
        }

        private void Renumber(int first)
        {
            for (int i = 0; i < Count; i++) this[i].Index = first + i;
        }

        private readonly int _appContactScriptHash;

        /// <summary>
        /// Initializes a new instance of the <see cref="GssiPhoneContactCollection"/> class.
        /// </summary>
        public GssiPhoneContactCollection()
        {
            Logger.Debug("Initializing new GssiPhoneContactCollection...");
            _appContactScriptHash = Game.GenerateHash("appcontacts");
            Logger.Debug("GssiPhoneContactCollection initialized!");
        }

        /// <summary>
        /// Update all the contacts in the collection.
        /// </summary>
        /// <param name="handle">The handle of the phone scaleform.</param>
        internal void Update(int handle)
        {
            int _selectedIndex = 0;

            // If we are in the Contacts menu
            if (Function.Call<int>(Hash.GET_NUMBER_OF_THREADS_RUNNING_THE_SCRIPT_WITH_THIS_HASH, _appContactScriptHash) > 0)
            {
                if (!_wasOpen) { _wasOpen = true; _probed = false; _openedAt = Game.GameTime; }
                if (!_probed)
                {
                    // ждём, пока игра заполнит свой список; своё пока не рисуем
                    if (Game.GameTime - _openedAt < 250) { foreach (GssiPhoneContact c0 in this) c0.Update(); return; }
                    _probed = true;
                    try
                    {
                        int at0 = GetSelectedIndex(handle);
                        if (at0 == 0)
                        {
                            InputEvent(handle, 1);          // вверх с первой строки — на последнюю занятую
                            Script.Wait(0);
                            int last = GetSelectedIndex(handle);
                            InputEvent(handle, 3);          // вниз — обратно на первую
                            Script.Wait(0);
                            if (GetSelectedIndex(handle) != 0) { InputEvent(handle, 1); Script.Wait(0); }
                            if (last >= 2 && last < 60) _base = last + 1;
                        }
                    }
                    catch { }
                    Renumber(_base > 0 ? _base : 40);
                }
                else if (Count > 0 && _base > 0 && this[Count - 1].Index != _base + Count - 1) Renumber(_base); // контакт добавили позже
                _shouldDraw = true;

                // Debug log all contacts indexes in the form: [0, 1, 2, ...]
                Logger.Debug("Current contact indexes: [" + string.Join(", ", this.ConvertAll(c => c.Index)) + "]");



                if (Game.IsControlPressed(Control.PhoneSelect))
                {
                    Logger.Debug("Reading the index of the selected contact...");
                    _selectedIndex = GetSelectedIndex(handle);  // We must use this function only when necessary since it contains Script.Wait(0)
                    Logger.Debug("Selected contact: " + _selectedIndex);
                }
            }
            else
            {
                _selectedIndex = -1;
                _wasOpen = false;
            }

            // Browsing every added contacts
            foreach (GssiPhoneContact contact in this)
            {
                contact.Update(); // Update sounds or Answer call when _callTimer has ended.

                if (_shouldDraw)
                {
                    contact.Draw(handle);
                }

                if (_selectedIndex != -1 && _selectedIndex == contact.Index)
                {
                    Logger.Debug("Contact has been selected for calling");

                    // Prevent original contact to be called
                    Tools.Scripts.TerminateScript("appcontacts");
                    Logger.Debug("Script killed!");

                    Logger.Debug("Calling contact...");
                    contact.Call();
                    DisplayCallUI(handle, contact.Name, "CELL_211", contact.Icon.Name.SetBold(contact.Bold));
                    Logger.Debug("Contact called!");

                    Script.Wait(10);

                    Logger.Debug("Removing notification...");
                    Tools.Ui.RemoveActiveNotification();
                    Logger.Debug("Notification removed!");
                }

            }
            _shouldDraw = false;
        }

        /// <summary>
        /// Display the current call on the phone.
        /// </summary>
        /// <param name="handle">The handle of the phone scaleform.</param>
        /// <param name="contactName">Contact name to display</param>
        /// <param name="statusText">CELL_211 = "DIALING..." / CELL_219 = "CONNECTED"</param>
        /// <param name="picName">Contact icon to display</param>
        public static void DisplayCallUI(int handle, string contactName, string statusText = "CELL_211", string picName = "CELL_300")
        {
            string dialText = Game.GetLocalizedString(statusText); // "DIALING..." translated in current game's language

            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, handle, "SET_DATA_SLOT");
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 4);
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 0);
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 3);

            Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "STRING");
            Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PHONE_NUMBER, contactName, -1);
            Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);

            Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "CELL_2000");
            Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, picName);
            Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);

            Function.Call(Hash.BEGIN_TEXT_COMMAND_SCALEFORM_STRING, "STRING");
            Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PHONE_NUMBER, dialText, -1);
            Function.Call(Hash.END_TEXT_COMMAND_SCALEFORM_STRING);

            Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);

            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, handle, "DISPLAY_VIEW");
            Function.Call(Hash.SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT, 4);
            Function.Call(Hash.END_SCALEFORM_MOVIE_METHOD);
        }

        /// <summary>
        /// Get the index of the current highlighted contact.
        /// </summary>
        /// <param name="handle">The handle of the phone scaleform.</param>
        /// <returns>Index of the highlighted contact</returns>
        internal int GetSelectedIndex(int handle)
        {
            Function.Call(Hash.BEGIN_SCALEFORM_MOVIE_METHOD, handle, "GET_CURRENT_SELECTION");
            int num = Function.Call<int>(Hash.END_SCALEFORM_MOVIE_METHOD_RETURN_VALUE);
            while (!Function.Call<bool>(Hash.IS_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_READY, num))
            {
                Script.Wait(0);
            }
            int data = Function.Call<int>(Hash.GET_SCALEFORM_MOVIE_METHOD_RETURN_VALUE_INT, num);
            return data;
        }

    }
}