#define UNICODE
#define _UNICODE
#define WIN32_LEAN_AND_MEAN
#define NOMINMAX
#include <windows.h>
#include <commctrl.h>
#include <string>
#include <vector>
#include <fstream>
#include <sstream>
#include <cstdlib>
#include <locale>
#include <codecvt>

#pragma comment(lib, "comctl32.lib")

struct Item {
    std::wstring name;
    std::wstring details;
    int quantity = 1;
    std::wstring category = L"Filament";
    std::wstring brand;
    std::wstring type;
    std::wstring color;
    std::wstring diameter;
    std::wstring material;
    std::wstring notes;
    int spoolWeight = 1000;
};

enum Page { Filament, Nozzles, Overview, Shopping, PageCount };
static const wchar_t* pageNames[] = { L"Filament", L"Nozzles", L"Overview", L"Shopping list" };
static std::vector<Item> inventory[3];
static HWND windowHandle, lists[PageCount], quantityCombo, statusText;
static std::wstring dataFile;
static int selectedPage = Filament;
static HBRUSH backgroundBrush, panelBrush, inputBrush;

static constexpr COLORREF Ink = RGB(12, 12, 13);
static constexpr COLORREF Panel = RGB(23, 23, 25);
static constexpr COLORREF Raised = RGB(39, 39, 42);
static constexpr COLORREF Border = RGB(58, 58, 62);
static constexpr COLORREF MainText = RGB(246, 246, 247);
static constexpr COLORREF MutedText = RGB(157, 157, 163);
static constexpr COLORREF Accent = RGB(247, 247, 248);
static bool updatingQuantity;

static void Trace(const char* text) {
    std::ofstream out("C:\\Users\\Giampanos\\Documents\\Nias  Workshop 3d Printing Filament & Supplies\\Native Trial\\trial-debug.log", std::ios::app);
    out << text << '\n';
}

struct DialogField {
    int id;
    std::wstring label;
    std::vector<std::wstring> options;
    std::wstring value;
};

struct DialogState {
    int page;
    Item item;
    bool editing;
    bool done = false;
    bool accepted = false;
    HWND hwnd = nullptr;
    std::vector<DialogField> fields;
    std::vector<HWND> controls;
};

static std::wstring ReadText(HWND control) {
    int length = GetWindowTextLengthW(control);
    std::wstring value(length + 1, L'\0');
    if (length) GetWindowTextW(control, value.data(), length + 1);
    value.resize(length);
    return value;
}

static void SetStatus(const wchar_t* text) {
    SetWindowTextW(statusText, text);
}

static std::wstring Clean(std::wstring text) {
    for (auto& ch : text) if (ch == L'\t' || ch == L'\r' || ch == L'\n') ch = L' ';
    return text;
}

static void Save() {
    std::wofstream out(dataFile.c_str(), std::ios::trunc);
    if (!out) { SetStatus(L"Could not save trial data."); return; }
    out.imbue(std::locale(out.getloc(), new std::codecvt_utf8_utf16<wchar_t>));
    for (int page = 0; page < 3; ++page)
        for (const auto& item : inventory[page])
            out << page << L'\t' << Clean(item.name) << L'\t' << Clean(item.details)
                << L'\t' << Clean(item.category) << L'\t' << Clean(item.brand)
                << L'\t' << Clean(item.type) << L'\t' << Clean(item.color)
                << L'\t' << Clean(item.diameter) << L'\t' << Clean(item.material)
                << L'\t' << Clean(item.notes) << L'\t' << item.spoolWeight
                << L'\t' << item.quantity << L'\n';
    SetStatus(L"Trial inventory saved separately.");
}

static void Load() {
    std::wifstream in(dataFile.c_str());
    in.imbue(std::locale(in.getloc(), new std::codecvt_utf8_utf16<wchar_t>));
    std::wstring line;
    while (std::getline(in, line)) {
        std::wistringstream row(line);
        int page = -1, quantity = 1;
        std::vector<std::wstring> fields;
        std::wstring field;
        while (std::getline(row, field, L'\t')) fields.push_back(field);
        if (fields.size() < 12) continue;
        try { page = std::stoi(fields[0]); } catch (...) { continue; }
        try { quantity = std::stoi(fields[11]); } catch (...) { quantity = 1; }
        if (page < 0 || page >= 3) continue;
        Item item;
        item.name = fields[1];
        item.details = fields[2];
        item.category = fields[3];
        item.brand = fields[4];
        item.type = fields[5];
        item.color = fields[6];
        item.diameter = fields[7];
        item.material = fields[8];
        item.notes = fields[9];
        try { item.spoolWeight = std::stoi(fields[10]); } catch (...) { item.spoolWeight = 1000; }
        item.quantity = quantity;
        inventory[page].push_back(std::move(item));
    }
}

static std::wstring Join(const std::wstring& left, const std::wstring& right, const wchar_t* separator) {
    if (left.empty()) return right;
    if (right.empty()) return left;
    return left + separator + right;
}

static std::wstring ItemName(const Item& item, int page) {
    if (page == Filament) return Join(Join(item.brand, item.type, L"  ·  "), item.color, L"  ·  ");
    if (page == Nozzles) return Join(item.brand, item.type, L"  ·  ");
    if (page == Overview)
        return Join(item.category, item.name.empty() ? Join(Join(item.brand, item.type, L"  ·  "), item.color, L"  ·  ") : item.name, L"   ");
    return item.name;
}

static std::wstring ItemDetails(const Item& item, int page) {
    if (page == Filament)
        return std::to_wstring(item.spoolWeight) + L" g spool  ·  " + item.diameter;
    if (page == Nozzles)
        return Join(item.diameter, item.material, L"  ·  ");
    if (page == Overview) {
        if (item.category == L"FILAMENT")
            return std::to_wstring(item.spoolWeight) + L" g spool  ·  " + item.diameter;
        return Join(item.diameter, item.material, L"  ·  ");
    }
    return Join(item.details, item.notes, L"  ·  ");
}

static void AddRows(HWND list, const std::vector<Item>& items, int page) {
    ListView_DeleteAllItems(list);
    for (int i = 0; i < static_cast<int>(items.size()); ++i) {
        std::wstring name = ItemName(items[i], page);
        std::wstring details = ItemDetails(items[i], page);
        LVITEMW row{};
        row.mask = LVIF_TEXT;
        row.iItem = i;
        row.pszText = name.data();
        ListView_InsertItem(list, &row);
        ListView_SetItemText(list, i, 1, details.data());
        auto qty = std::to_wstring(items[i].quantity);
        ListView_SetItemText(list, i, 2, qty.data());
    }
}

static void RefreshLists() {
    AddRows(lists[Filament], inventory[Filament], Filament);
    AddRows(lists[Nozzles], inventory[Nozzles], Nozzles);
    AddRows(lists[Shopping], inventory[Shopping], Shopping);
    std::vector<Item> combined;
    combined.reserve(inventory[Filament].size() + inventory[Nozzles].size());
    for (auto item : inventory[Filament]) { item.category = L"FILAMENT"; combined.push_back(std::move(item)); }
    for (auto item : inventory[Nozzles]) { item.category = L"NOZZLE"; combined.push_back(std::move(item)); }
    AddRows(lists[Overview], combined, Overview);
}

static int CurrentPage() {
    return selectedPage;
}

static void SetQuantityDropdown(int quantity) {
    auto text = std::to_wstring(quantity);
    int index = static_cast<int>(SendMessageW(quantityCombo, CB_FINDSTRINGEXACT, static_cast<WPARAM>(-1), reinterpret_cast<LPARAM>(text.c_str())));
    if (index < 0) index = static_cast<int>(SendMessageW(quantityCombo, CB_ADDSTRING, 0, reinterpret_cast<LPARAM>(text.c_str())));
    updatingQuantity = true;
    SendMessageW(quantityCombo, CB_SETCURSEL, index, 0);
    updatingQuantity = false;
}

static bool SelectedSource(int& page, int& index) {
    page = selectedPage;
    index = ListView_GetNextItem(lists[selectedPage], -1, LVNI_SELECTED);
    if (index < 0) return false;
    if (selectedPage == Overview) {
        if (index < static_cast<int>(inventory[Filament].size())) page = Filament;
        else {
            index -= static_cast<int>(inventory[Filament].size());
            page = Nozzles;
        }
    }
    return page >= Filament && page <= Shopping && index >= 0 && index < static_cast<int>(inventory[page].size());
}

static void UpdateVisibleQuantity(int page, int index, int quantity) {
    auto value = std::to_wstring(quantity);
    if (page == Filament) {
        ListView_SetItemText(lists[Filament], index, 2, value.data());
        ListView_SetItemText(lists[Overview], index, 2, value.data());
    } else if (page == Nozzles) {
        ListView_SetItemText(lists[Nozzles], index, 2, value.data());
        ListView_SetItemText(lists[Overview], static_cast<int>(inventory[Filament].size()) + index, 2, value.data());
    } else {
        ListView_SetItemText(lists[Shopping], index, 2, value.data());
    }
}

static void Layout(HWND hwnd) {
    RECT r{};
    GetClientRect(hwnd, &r);
    int width = r.right, height = r.bottom;
    MoveWindow(GetDlgItem(hwnd, 201), 18, 104, 124, 40, TRUE);
    MoveWindow(GetDlgItem(hwnd, 202), 150, 104, 124, 40, TRUE);
    MoveWindow(GetDlgItem(hwnd, 203), 282, 104, 124, 40, TRUE);
    MoveWindow(GetDlgItem(hwnd, 204), width - 162, 104, 144, 40, TRUE);
    int left = 20, top = 162;
    MoveWindow(GetDlgItem(hwnd, 101), left, top, 150, 38, TRUE);
    MoveWindow(GetDlgItem(hwnd, 105), left + 158, top, 72, 38, TRUE);
    MoveWindow(GetDlgItem(hwnd, 102), left + 238, top, 82, 38, TRUE);
    MoveWindow(GetDlgItem(hwnd, 106), width - 184, top + 5, 38, 28, TRUE);
    MoveWindow(quantityCombo, width - 140, top + 2, 118, 150, TRUE);
    for (int i = 0; i < PageCount; ++i)
    {
        int innerWidth = width - 40;
        MoveWindow(lists[i], left, top + 48, innerWidth, height - top - 102, TRUE);
        ListView_SetColumnWidth(lists[i], 0, innerWidth / 2);
        ListView_SetColumnWidth(lists[i], 1, innerWidth / 2 - 100);
        ListView_SetColumnWidth(lists[i], 2, 88);
    }
    MoveWindow(statusText, 18, height - 28, width - 36, 20, TRUE);
}

static void SetPage(int page) {
    selectedPage = page;
    for (int i = 0; i < PageCount; ++i) ShowWindow(lists[i], i == page ? SW_SHOW : SW_HIDE);
    for (int i = 0; i < PageCount; ++i) InvalidateRect(GetDlgItem(windowHandle, 201 + i), nullptr, TRUE);
    const wchar_t* addText = page == Filament ? L"＋  Add filament" :
        page == Nozzles ? L"＋  Add nozzle" : page == Shopping ? L"＋  Add shopping item" : L"Add from inventory tabs";
    SetWindowTextW(GetDlgItem(windowHandle, 101), addText);
    ShowWindow(GetDlgItem(windowHandle, 101), page == Overview ? SW_HIDE : SW_SHOW);
    InvalidateRect(windowHandle, nullptr, TRUE);
}

static LRESULT CALLBACK ItemDialogProc(HWND hwnd, UINT message, WPARAM wParam, LPARAM lParam) {
    auto* state = reinterpret_cast<DialogState*>(GetWindowLongPtrW(hwnd, GWLP_USERDATA));
    if (message == WM_NCCREATE) {
        auto* create = reinterpret_cast<CREATESTRUCTW*>(lParam);
        state = static_cast<DialogState*>(create->lpCreateParams);
        state->hwnd = hwnd;
        SetWindowLongPtrW(hwnd, GWLP_USERDATA, reinterpret_cast<LONG_PTR>(state));
    }
    if (!state) return DefWindowProcW(hwnd, message, wParam, lParam);

    switch (message) {
    case WM_CREATE: {
        Trace("WM_CREATE begin");
        HFONT font = CreateFontW(-17, 0, 0, 0, FW_NORMAL, FALSE, FALSE, FALSE, DEFAULT_CHARSET,
            OUT_DEFAULT_PRECIS, CLIP_DEFAULT_PRECIS, CLEARTYPE_QUALITY, DEFAULT_PITCH, L"Segoe UI");
        int y = 14;
        for (auto& field : state->fields) {
            HWND label = CreateWindowExW(0, L"STATIC", field.label.c_str(), WS_CHILD | WS_VISIBLE,
                18, y, 370, 19, hwnd, nullptr, nullptr, nullptr);
            HWND input;
            if (!field.options.empty()) {
                input = CreateWindowExW(WS_EX_CLIENTEDGE, L"COMBOBOX", L"",
                    WS_CHILD | WS_VISIBLE | WS_VSCROLL | CBS_DROPDOWNLIST,
                    18, y + 20, 382, 250, hwnd, reinterpret_cast<HMENU>(static_cast<INT_PTR>(field.id)),
                    GetModuleHandleW(nullptr), nullptr);
                int selected = -1;
                for (int i = 0; i < static_cast<int>(field.options.size()); ++i) {
                    int index = static_cast<int>(SendMessageW(input, CB_ADDSTRING, 0, reinterpret_cast<LPARAM>(field.options[i].c_str())));
                    if (field.options[i] == field.value) selected = index;
                }
                if (selected < 0 && !field.value.empty())
                    selected = static_cast<int>(SendMessageW(input, CB_ADDSTRING, 0, reinterpret_cast<LPARAM>(field.value.c_str())));
                if (selected >= 0) SendMessageW(input, CB_SETCURSEL, selected, 0);
            } else {
                DWORD style = WS_CHILD | WS_VISIBLE | ES_AUTOHSCROLL;
                if (field.id == 105 || field.id == 106) style |= ES_NUMBER;
                input = CreateWindowExW(WS_EX_CLIENTEDGE, L"EDIT", field.value.c_str(), style,
                    18, y + 20, 382, 30, hwnd, reinterpret_cast<HMENU>(static_cast<INT_PTR>(field.id)),
                    GetModuleHandleW(nullptr), nullptr);
            }
            SendMessageW(label, WM_SETFONT, reinterpret_cast<WPARAM>(font), TRUE);
            SendMessageW(input, WM_SETFONT, reinterpret_cast<WPARAM>(font), TRUE);
            state->controls.push_back(input);
            y += 54;
        }
        int buttonsY = y + 8;
        CreateWindowExW(0, L"BUTTON", L"Save", WS_CHILD | WS_VISIBLE | BS_OWNERDRAW,
            218, buttonsY, 86, 36, hwnd, reinterpret_cast<HMENU>(900), nullptr, nullptr);
        CreateWindowExW(0, L"BUTTON", L"Cancel", WS_CHILD | WS_VISIBLE | BS_OWNERDRAW,
            314, buttonsY, 86, 36, hwnd, reinterpret_cast<HMENU>(901), nullptr, nullptr);
        SendMessageW(GetDlgItem(hwnd, 900), WM_SETFONT, reinterpret_cast<WPARAM>(font), TRUE);
        SendMessageW(GetDlgItem(hwnd, 901), WM_SETFONT, reinterpret_cast<WPARAM>(font), TRUE);
        return 0;
    }
    case WM_CTLCOLORSTATIC: {
        HDC dc = reinterpret_cast<HDC>(wParam);
        SetBkMode(dc, TRANSPARENT);
        SetTextColor(dc, MutedText);
        return reinterpret_cast<LRESULT>(backgroundBrush);
    }
    case WM_CTLCOLOREDIT: {
        HDC dc = reinterpret_cast<HDC>(wParam);
        SetBkColor(dc, Raised);
        SetTextColor(dc, MainText);
        return reinterpret_cast<LRESULT>(inputBrush);
    }
    case WM_CTLCOLORLISTBOX: {
        HDC dc = reinterpret_cast<HDC>(wParam);
        SetBkColor(dc, Raised);
        SetTextColor(dc, MainText);
        return reinterpret_cast<LRESULT>(inputBrush);
    }
    case WM_ERASEBKGND: {
        RECT r{};
        GetClientRect(hwnd, &r);
        FillRect(reinterpret_cast<HDC>(wParam), &r, backgroundBrush);
        return 1;
    }
    case WM_DRAWITEM: {
        auto* draw = reinterpret_cast<DRAWITEMSTRUCT*>(lParam);
        bool save = draw->CtlID == 900;
        HBRUSH brush = CreateSolidBrush(save ? Accent : Raised);
        HPEN pen = CreatePen(PS_SOLID, 1, save ? Accent : Border);
        auto oldBrush = SelectObject(draw->hDC, brush);
        auto oldPen = SelectObject(draw->hDC, pen);
        RoundRect(draw->hDC, draw->rcItem.left, draw->rcItem.top, draw->rcItem.right, draw->rcItem.bottom, 14, 14);
        SetBkMode(draw->hDC, TRANSPARENT);
        SetTextColor(draw->hDC, save ? Ink : MainText);
        wchar_t label[32]{};
        GetWindowTextW(draw->hwndItem, label, 32);
        RECT textRect = draw->rcItem;
        DrawTextW(draw->hDC, label, -1, &textRect, DT_CENTER | DT_VCENTER | DT_SINGLELINE);
        SelectObject(draw->hDC, oldBrush);
        SelectObject(draw->hDC, oldPen);
        DeleteObject(brush);
        DeleteObject(pen);
        return TRUE;
    }
    case WM_COMMAND:
        if (LOWORD(wParam) == 901 || LOWORD(wParam) == IDCANCEL) {
            state->done = true;
            DestroyWindow(hwnd);
            return 0;
        }
        if (LOWORD(wParam) == 900) {
            std::vector<std::wstring> values;
            for (auto control : state->controls) values.push_back(ReadText(control));
            Item item = state->item;
            if (state->page == Filament) {
                item.brand = values[0]; item.type = values[1]; item.color = values[2]; item.diameter = values[3];
                item.spoolWeight = std::max(1, _wtoi(values[4].c_str()));
                item.quantity = std::max(0, _wtoi(values[5].c_str()));
                item.notes = values[6];
                item.name = Join(Join(item.brand, item.type, L"  ·  "), item.color, L"  ·  ");
                item.details = std::to_wstring(item.spoolWeight) + L" g spool  ·  " + item.diameter;
            } else if (state->page == Nozzles) {
                item.brand = values[0]; item.type = values[1]; item.diameter = values[2]; item.material = values[3];
                item.quantity = std::max(0, _wtoi(values[4].c_str()));
                item.notes = values[5];
                item.name = Join(item.brand, item.type, L"  ·  ");
                item.details = Join(item.diameter, item.material, L"  ·  ");
            } else {
                item.category = values[0];
                item.name = values[1];
                item.details = values[2];
                item.quantity = std::max(0, _wtoi(values[3].c_str()));
                item.notes = values[4];
            }
            if (item.name.empty() || item.quantity < 1) {
                MessageBoxW(hwnd, item.name.empty() ? L"Enter an item name first." : L"Quantity must be at least 1.",
                    L"Nias Workshop", MB_OK | MB_ICONINFORMATION);
                return 0;
            }
            state->item = std::move(item);
            state->accepted = true;
            state->done = true;
            DestroyWindow(hwnd);
            return 0;
        }
        return 0;
    case WM_CLOSE:
        state->done = true;
        DestroyWindow(hwnd);
        return 0;
    }
    return DefWindowProcW(hwnd, message, wParam, lParam);
}

static std::vector<DialogField> ItemFields(int page, const Item& item) {
    if (page == Filament) return {
        { 101, L"Brand", { L"3D-Fuel", L"Anycubic", L"Atomic", L"Bambu Lab", L"Creality", L"eSUN", L"Elegoo", L"Hatchbox", L"Inland", L"Overture", L"Polymaker", L"Prusament", L"SUNLU", L"Other" }, item.brand.empty() ? L"Other" : item.brand },
        { 102, L"Filament type", { L"PLA Basic", L"PLA", L"PLA+", L"PLA Matte", L"PLA Silk", L"PETG", L"PETG-CF", L"ABS", L"ASA", L"TPU", L"PA / Nylon", L"PC", L"Other" }, item.type.empty() ? L"PLA" : item.type },
        { 103, L"Color", { L"Black", L"White", L"Gray", L"Silver", L"Red", L"Orange", L"Yellow", L"Green", L"Blue", L"Purple", L"Pink", L"Other / custom" }, item.color.empty() ? L"Black" : item.color },
        { 104, L"Filament diameter", { L"1.75 mm", L"2.85 mm", L"3.00 mm" }, item.diameter.empty() ? L"1.75 mm" : item.diameter },
        { 105, L"Spool weight (grams)", {}, std::to_wstring(item.spoolWeight) },
        { 106, L"Spool count", {}, std::to_wstring(item.quantity) },
        { 107, L"Notes", {}, item.notes }
    };
    if (page == Nozzles) return {
        { 101, L"Printer brand", { L"Bambu Lab", L"Creality", L"Prusa", L"Anycubic", L"Elegoo", L"Flashforge", L"QIDI", L"Other" }, item.brand.empty() ? L"Bambu Lab" : item.brand },
        { 102, L"Nozzle system", { L"MK8", L"MK10", L"E3D V6", L"Volcano", L"E3D Revo", L"Prusa Nextruder", L"Bambu Lab X1/P1", L"Bambu Lab A1", L"Creality Unicorn", L"Other / custom" }, item.type.empty() ? L"MK8" : item.type },
        { 103, L"Diameter", { L"0.2 mm", L"0.25 mm", L"0.3 mm", L"0.4 mm", L"0.5 mm", L"0.6 mm", L"0.8 mm", L"1.0 mm", L"Other" }, item.diameter.empty() ? L"0.4 mm" : item.diameter },
        { 104, L"Material", { L"Brass", L"Plated copper", L"Stainless steel", L"Hardened steel", L"Tungsten carbide", L"Other" }, item.material.empty() ? L"Brass" : item.material },
        { 105, L"Quantity", {}, std::to_wstring(item.quantity) },
        { 107, L"Notes", {}, item.notes }
    };
    return {
        { 101, L"Item type", { L"Filament", L"Nozzle" }, item.category.empty() ? L"Filament" : item.category },
        { 102, L"Item name", {}, item.name },
        { 103, L"Details", {}, item.details },
        { 105, L"Quantity needed", {}, std::to_wstring(item.quantity) },
        { 107, L"Notes", {}, item.notes }
    };
}

static bool EditItemDialog(HWND owner, int page, const Item& initial, bool editing, Item& result) {
    static bool registered = false;
    if (!registered) {
        WNDCLASSEXW wc{ sizeof(wc) };
        wc.lpfnWndProc = ItemDialogProc;
        wc.hInstance = GetModuleHandleW(nullptr);
        wc.hCursor = LoadCursorW(nullptr, IDC_ARROW);
        wc.hbrBackground = backgroundBrush;
        wc.lpszClassName = L"NiasNativeTrialEntryDialog";
        RegisterClassExW(&wc);
        registered = true;
    }
    DialogState state{ page, initial, editing };
    state.fields = ItemFields(page, initial);
    int height = 50 + static_cast<int>(state.fields.size()) * 54 + 58;
    std::wstring title = editing ? L"Edit inventory item" : L"Add inventory item";
    EnableWindow(owner, FALSE);
    HWND dialog = CreateWindowExW(WS_EX_DLGMODALFRAME, L"NiasNativeTrialEntryDialog", title.c_str(),
        WS_POPUP | WS_CAPTION | WS_SYSMENU, CW_USEDEFAULT, CW_USEDEFAULT, 430, height,
        owner, nullptr, GetModuleHandleW(nullptr), &state);
    if (!dialog) { EnableWindow(owner, TRUE); return false; }
    RECT ownerRect{}, dialogRect{};
    GetWindowRect(owner, &ownerRect);
    GetWindowRect(dialog, &dialogRect);
    SetWindowPos(dialog, HWND_TOP,
        ownerRect.left + ((ownerRect.right - ownerRect.left) - (dialogRect.right - dialogRect.left)) / 2,
        ownerRect.top + ((ownerRect.bottom - ownerRect.top) - (dialogRect.bottom - dialogRect.top)) / 2,
        0, 0, SWP_NOSIZE | SWP_SHOWWINDOW);
    SetActiveWindow(dialog);
    MSG message{};
    while (!state.done && GetMessageW(&message, nullptr, 0, 0) > 0) {
        if (!IsDialogMessageW(dialog, &message)) {
            TranslateMessage(&message);
            DispatchMessageW(&message);
        }
    }
    EnableWindow(owner, TRUE);
    SetActiveWindow(owner);
    if (!state.accepted) return false;
    result = std::move(state.item);
    return true;
}

static void CreateList(HWND parent, int id) {
    HWND list = CreateWindowExW(WS_EX_CLIENTEDGE, WC_LISTVIEWW, L"",
        WS_CHILD | WS_VISIBLE | LVS_REPORT | LVS_NOCOLUMNHEADER | LVS_SINGLESEL | LVS_SHOWSELALWAYS,
        0, 0, 0, 0, parent, reinterpret_cast<HMENU>(static_cast<INT_PTR>(id)),
        GetModuleHandleW(nullptr), nullptr);
    ListView_SetExtendedListViewStyle(list, LVS_EX_FULLROWSELECT | LVS_EX_DOUBLEBUFFER);
    ListView_SetBkColor(list, Ink);
    ListView_SetTextBkColor(list, Ink);
    ListView_SetTextColor(list, MainText);
    LVCOLUMNW col{};
    col.mask = LVCF_TEXT | LVCF_WIDTH;
    col.pszText = const_cast<wchar_t*>(L"Item"); col.cx = 300; ListView_InsertColumn(list, 0, &col);
    col.pszText = const_cast<wchar_t*>(L"Details"); col.cx = 440; ListView_InsertColumn(list, 1, &col);
    col.pszText = const_cast<wchar_t*>(L"Qty"); col.cx = 75; ListView_InsertColumn(list, 2, &col);
    lists[id] = list;
}

static LRESULT CALLBACK WindowProc(HWND hwnd, UINT message, WPARAM wParam, LPARAM lParam) {
    switch (message) {
    case WM_CREATE: {
        windowHandle = hwnd;
        backgroundBrush = CreateSolidBrush(Ink);
        panelBrush = CreateSolidBrush(Panel);
        inputBrush = CreateSolidBrush(Raised);
        INITCOMMONCONTROLSEX init{ sizeof(init), ICC_TAB_CLASSES | ICC_LISTVIEW_CLASSES };
        InitCommonControlsEx(&init);
        for (int i = 0; i < PageCount; ++i) CreateList(hwnd, i);
        Trace("lists created");
        for (int i = 0; i < PageCount; ++i)
            CreateWindowExW(0, L"BUTTON", pageNames[i], WS_CHILD | WS_VISIBLE | BS_OWNERDRAW,
                0, 0, 0, 0, hwnd, reinterpret_cast<HMENU>(static_cast<INT_PTR>(201 + i)), nullptr, nullptr);
        CreateWindowExW(0, L"BUTTON", L"＋  Add filament", WS_CHILD | WS_VISIBLE | BS_OWNERDRAW,
            0, 0, 0, 0, hwnd, reinterpret_cast<HMENU>(101), nullptr, nullptr);
        CreateWindowExW(0, L"BUTTON", L"Edit", WS_CHILD | WS_VISIBLE | BS_OWNERDRAW,
            0, 0, 0, 0, hwnd, reinterpret_cast<HMENU>(105), nullptr, nullptr);
        CreateWindowExW(0, L"BUTTON", L"Delete", WS_CHILD | WS_VISIBLE | BS_OWNERDRAW,
            0, 0, 0, 0, hwnd, reinterpret_cast<HMENU>(102), nullptr, nullptr);
        CreateWindowExW(0, L"STATIC", L"Qty", WS_CHILD | WS_VISIBLE | SS_CENTER,
            0, 0, 0, 0, hwnd, reinterpret_cast<HMENU>(106), nullptr, nullptr);
        quantityCombo = CreateWindowExW(WS_EX_CLIENTEDGE, L"COMBOBOX", L"",
            WS_CHILD | WS_VISIBLE | WS_VSCROLL | CBS_DROPDOWNLIST,
            0, 0, 0, 0, hwnd, reinterpret_cast<HMENU>(104), GetModuleHandleW(nullptr), nullptr);
        for (int quantity = 0; quantity <= 100; ++quantity) {
            auto value = std::to_wstring(quantity);
            SendMessageW(quantityCombo, CB_ADDSTRING, 0, reinterpret_cast<LPARAM>(value.c_str()));
        }
        SendMessageW(quantityCombo, CB_SETCURSEL, 1, 0);
        statusText = CreateWindowExW(0, L"STATIC", L"Native trial — data is stored separately from the current app.",
            WS_CHILD | WS_VISIBLE | SS_LEFT, 0, 0, 0, 0, hwnd, nullptr, nullptr, nullptr);
        HFONT font = CreateFontW(-18, 0, 0, 0, FW_NORMAL, FALSE, FALSE, FALSE, DEFAULT_CHARSET,
            OUT_DEFAULT_PRECIS, CLIP_DEFAULT_PRECIS, CLEARTYPE_QUALITY, DEFAULT_PITCH, L"Segoe UI");
        for (HWND control : { quantityCombo, statusText, GetDlgItem(hwnd, 106) })
            SendMessageW(control, WM_SETFONT, reinterpret_cast<WPARAM>(font), TRUE);
        SendMessageW(GetDlgItem(hwnd, 101), WM_SETFONT, reinterpret_cast<WPARAM>(font), TRUE);
        SendMessageW(GetDlgItem(hwnd, 102), WM_SETFONT, reinterpret_cast<WPARAM>(font), TRUE);
        SendMessageW(GetDlgItem(hwnd, 105), WM_SETFONT, reinterpret_cast<WPARAM>(font), TRUE);
        for (int i = 0; i < PageCount; ++i) SendMessageW(GetDlgItem(hwnd, 201 + i), WM_SETFONT, reinterpret_cast<WPARAM>(font), TRUE);
        dataFile.resize(32768);
        Trace("controls created; load begins");
        auto length = GetEnvironmentVariableW(L"LOCALAPPDATA", dataFile.data(), static_cast<DWORD>(dataFile.size()));
        dataFile.resize(length);
        dataFile += L"\\NiasWorkshopNativeTrialV2.tsv";
        Load();
        Trace("load complete");
        RefreshLists();
        Trace("refresh complete");
        SetPage(Filament);
        Trace("page set");
        Layout(hwnd);
        Trace("WM_CREATE complete");
        return 0;
    }
    case WM_SIZE:
        if (lists[0]) Layout(hwnd);
        return 0;
    case WM_ERASEBKGND: {
        RECT r{};
        GetClientRect(hwnd, &r);
        FillRect(reinterpret_cast<HDC>(wParam), &r, backgroundBrush);
        return 1;
    }
    case WM_PAINT: {
        PAINTSTRUCT ps{};
        HDC dc = BeginPaint(hwnd, &ps);
        RECT header{ 0, 0, 32767, 92 };
        FillRect(dc, &header, panelBrush);
        RECT mark{ 22, 25, 64, 67 };
        HBRUSH white = CreateSolidBrush(Accent);
        HPEN none = CreatePen(PS_NULL, 0, Accent);
        auto oldBrush = SelectObject(dc, white);
        auto oldPen = SelectObject(dc, none);
        RoundRect(dc, mark.left, mark.top, mark.right, mark.bottom, 12, 12);
        SetBkMode(dc, TRANSPARENT);
        SetTextColor(dc, Ink);
        HFONT markFont = CreateFontW(-27, 0, 0, 0, FW_BOLD, FALSE, FALSE, FALSE, DEFAULT_CHARSET,
            OUT_DEFAULT_PRECIS, CLIP_DEFAULT_PRECIS, CLEARTYPE_QUALITY, DEFAULT_PITCH, L"Segoe UI");
        auto oldFont = SelectObject(dc, markFont);
        RECT markText = mark;
        DrawTextW(dc, L"N", -1, &markText, DT_CENTER | DT_VCENTER | DT_SINGLELINE);
        SelectObject(dc, oldFont);
        DeleteObject(markFont);
        SetTextColor(dc, MainText);
        HFONT titleFont = CreateFontW(-25, 0, 0, 0, FW_BOLD, FALSE, FALSE, FALSE, DEFAULT_CHARSET,
            OUT_DEFAULT_PRECIS, CLIP_DEFAULT_PRECIS, CLEARTYPE_QUALITY, DEFAULT_PITCH, L"Segoe UI");
        oldFont = SelectObject(dc, titleFont);
        RECT title{ 76, 15, 520, 47 };
        DrawTextW(dc, L"Nias Workshop", -1, &title, DT_LEFT | DT_VCENTER | DT_SINGLELINE);
        SelectObject(dc, oldFont);
        DeleteObject(titleFont);
        SetTextColor(dc, MutedText);
        HFONT subFont = CreateFontW(-12, 0, 0, 0, FW_BOLD, FALSE, FALSE, FALSE, DEFAULT_CHARSET,
            OUT_DEFAULT_PRECIS, CLIP_DEFAULT_PRECIS, CLEARTYPE_QUALITY, DEFAULT_PITCH, L"Segoe UI");
        oldFont = SelectObject(dc, subFont);
        RECT subtitle{ 78, 57, 520, 78 };
        DrawTextW(dc, L"3D PRINTING FILAMENT & SUPPLIES", -1, &subtitle, DT_LEFT | DT_VCENTER | DT_SINGLELINE);
        SelectObject(dc, oldFont);
        DeleteObject(subFont);
        SelectObject(dc, oldBrush);
        SelectObject(dc, oldPen);
        DeleteObject(white);
        DeleteObject(none);
        EndPaint(hwnd, &ps);
        return 0;
    }
    case WM_DRAWITEM: {
        auto* draw = reinterpret_cast<DRAWITEMSTRUCT*>(lParam);
        int id = static_cast<int>(draw->CtlID);
        bool nav = id >= 201 && id < 201 + PageCount;
        bool active = nav && id == 201 + selectedPage;
        COLORREF fill = (id == 101 || active) ? Accent : Raised;
        COLORREF foreground = (id == 101 || active) ? Ink : (id == 102 ? RGB(235, 146, 146) : MutedText);
        HBRUSH brush = CreateSolidBrush(fill);
        HPEN pen = CreatePen(PS_SOLID, 1, (id == 101 || active) ? fill : Border);
        auto oldBrush = SelectObject(draw->hDC, brush);
        auto oldPen = SelectObject(draw->hDC, pen);
        RoundRect(draw->hDC, draw->rcItem.left, draw->rcItem.top, draw->rcItem.right, draw->rcItem.bottom, 18, 18);
        SetBkMode(draw->hDC, TRANSPARENT);
        SetTextColor(draw->hDC, foreground);
        wchar_t label[128]{};
        GetWindowTextW(draw->hwndItem, label, 128);
        RECT textRect = draw->rcItem;
        DrawTextW(draw->hDC, label, -1, &textRect, DT_CENTER | DT_VCENTER | DT_SINGLELINE);
        SelectObject(draw->hDC, oldBrush);
        SelectObject(draw->hDC, oldPen);
        DeleteObject(brush);
        DeleteObject(pen);
        return TRUE;
    }
    case WM_CTLCOLORSTATIC: {
        HDC dc = reinterpret_cast<HDC>(wParam);
        SetBkMode(dc, TRANSPARENT);
        SetTextColor(dc, MutedText);
        return reinterpret_cast<LRESULT>(backgroundBrush);
    }
    case WM_CTLCOLOREDIT: {
        HDC dc = reinterpret_cast<HDC>(wParam);
        SetBkColor(dc, Raised);
        SetTextColor(dc, MainText);
        return reinterpret_cast<LRESULT>(inputBrush);
    }
    case WM_NOTIFY: {
        auto* header = reinterpret_cast<NMHDR*>(lParam);
        if (header->code == NM_CUSTOMDRAW) {
            auto* draw = reinterpret_cast<NMLVCUSTOMDRAW*>(lParam);
            if (draw->nmcd.dwDrawStage == CDDS_PREPAINT) return CDRF_NOTIFYITEMDRAW;
            if (draw->nmcd.dwDrawStage == CDDS_ITEMPREPAINT) {
                draw->clrText = MainText;
                draw->clrTextBk = Ink;
                return CDRF_NOTIFYSUBITEMDRAW;
            }
            if (draw->nmcd.dwDrawStage == (CDDS_ITEMPREPAINT | CDDS_SUBITEM)) {
                draw->clrText = draw->iSubItem == 0 ? MainText : MutedText;
                draw->clrTextBk = Ink;
                return CDRF_DODEFAULT;
            }
        }
        if (header->code == LVN_ITEMCHANGED) {
            auto* change = reinterpret_cast<NMLISTVIEW*>(lParam);
            if ((change->uChanged & LVIF_STATE) && (change->uNewState & LVIS_SELECTED) && change->iItem >= 0) {
                int page = CurrentPage(), index = change->iItem;
                if (page == Overview) {
                    if (index < static_cast<int>(inventory[Filament].size())) page = Filament;
                    else { index -= static_cast<int>(inventory[Filament].size()); page = Nozzles; }
                }
                if (page >= Filament && page <= Shopping && index < static_cast<int>(inventory[page].size()))
                    SetQuantityDropdown(inventory[page][index].quantity);
            }
        }
        return 0;
    }
    case WM_COMMAND:
        if (LOWORD(wParam) >= 201 && LOWORD(wParam) < 201 + PageCount) {
            SetPage(LOWORD(wParam) - 201);
            return 0;
        }
        if (LOWORD(wParam) == 104 && HIWORD(wParam) == CBN_SELCHANGE && !updatingQuantity) {
            int page, index;
            if (SelectedSource(page, index)) {
                wchar_t text[32]{};
                int choice = static_cast<int>(SendMessageW(quantityCombo, CB_GETCURSEL, 0, 0));
                SendMessageW(quantityCombo, CB_GETLBTEXT, choice, reinterpret_cast<LPARAM>(text));
                int quantity = std::max(0, _wtoi(text));
                if (quantity == 0) {
                    inventory[page].erase(inventory[page].begin() + index);
                    Save();
                    RefreshLists();
                    SendMessageW(quantityCombo, CB_SETCURSEL, static_cast<WPARAM>(-1), 0);
                } else {
                    inventory[page][index].quantity = quantity;
                    Save();
                    UpdateVisibleQuantity(page, index, quantity);
                }
            } else {
                SetStatus(L"Select an inventory row to change its quantity.");
            }
            return 0;
        }
        if (LOWORD(wParam) == 101) {
            int page = CurrentPage();
            if (page == Overview) return 0;
            Item item;
            if (page == Filament) { item.brand = L"Other"; item.type = L"PLA"; item.color = L"Black"; item.diameter = L"1.75 mm"; }
            if (page == Nozzles) { item.brand = L"Bambu Lab"; item.type = L"MK8"; item.diameter = L"0.4 mm"; item.material = L"Brass"; }
            item.quantity = 1;
            Item edited;
            if (EditItemDialog(hwnd, page, item, false, edited)) {
                inventory[page].push_back(std::move(edited));
                Save();
                RefreshLists();
            }
            return 0;
        }
        if (LOWORD(wParam) == 105) {
            int page, index;
            if (!SelectedSource(page, index)) { SetStatus(L"Select an inventory row to edit."); return 0; }
            Item edited;
            if (EditItemDialog(hwnd, page, inventory[page][index], true, edited)) {
                inventory[page][index] = std::move(edited);
                Save();
                RefreshLists();
            }
            return 0;
        }
        if (LOWORD(wParam) == 102) {
            int page, index;
            if (!SelectedSource(page, index)) { SetStatus(L"Select an inventory row to delete."); return 0; }
            if (MessageBoxW(hwnd, L"Delete the selected inventory item?", L"Confirm delete", MB_YESNO | MB_ICONWARNING) == IDYES) {
                inventory[page].erase(inventory[page].begin() + index);
                Save();
                RefreshLists();
            }
            return 0;
        }
        return 0;
    case WM_DESTROY:
        DeleteObject(backgroundBrush);
        DeleteObject(panelBrush);
        DeleteObject(inputBrush);
        PostQuitMessage(0);
        return 0;
    }
    return DefWindowProcW(hwnd, message, wParam, lParam);
}

int WINAPI wWinMain(HINSTANCE instance, HINSTANCE, PWSTR, int show) {
    Trace("wWinMain begin");
    INITCOMMONCONTROLSEX init{ sizeof(init), ICC_TAB_CLASSES | ICC_LISTVIEW_CLASSES };
    InitCommonControlsEx(&init);
    WNDCLASSEXW wc{ sizeof(wc) };
    wc.lpfnWndProc = WindowProc;
    wc.hInstance = instance;
    wc.hCursor = LoadCursorW(nullptr, IDC_ARROW);
    wc.hbrBackground = reinterpret_cast<HBRUSH>(COLOR_WINDOW + 1);
    wc.lpszClassName = L"NiasNativeTrialWindow";
    wc.hIcon = LoadIconW(instance, MAKEINTRESOURCEW(101));
    wc.hIconSm = wc.hIcon;
    auto atom = RegisterClassExW(&wc);
    Trace(atom ? "class registered" : "class registration failed");
    auto hwnd = CreateWindowExW(0, wc.lpszClassName, L"Nias Workshop — Native Trial",
        WS_OVERLAPPEDWINDOW, CW_USEDEFAULT, CW_USEDEFAULT, 1100, 700,
        nullptr, nullptr, instance, nullptr);
    if (!hwnd) return 1;
    Trace("main window created");
    ShowWindow(hwnd, show == SW_HIDE ? SW_SHOW : show);
    UpdateWindow(hwnd);
    Trace("main window shown");
    MSG msg{};
    while (GetMessageW(&msg, nullptr, 0, 0) > 0) {
        TranslateMessage(&msg);
        DispatchMessageW(&msg);
    }
    return static_cast<int>(msg.wParam);
}
