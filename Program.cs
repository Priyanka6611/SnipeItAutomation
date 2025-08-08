using Microsoft.Playwright;
using System;
using System.Threading.Tasks;

class Program
{
    // Handles selecting values from Select2 dropdowns that load via AJAX
    static async Task PickFromSelect2Async(IPage page, string containerId, string searchText, string? exactMatch = null)
    {
        // Open dropdown
        await page.Locator($"span#{containerId}").ClickAsync();

        // Find search field in the opened dropdown
        var searchBox = page.Locator(".select2-container--open .select2-search__field").First;
        await searchBox.FillAsync(searchText);

        // Wait for options to appear
        var options = page.Locator(".select2-results__option");
        await options.First.WaitForAsync();

        // Select either first option or exact match if specified
        if (string.IsNullOrEmpty(exactMatch))
        {
            await page.Keyboard.PressAsync("Enter");
        }
        else
        {
            await page.Locator($".select2-results__option:has-text('{exactMatch}')").First.ClickAsync();
        }

        // Ensure dropdown closes before continuing
        await page.Locator(".select2-container--open").First.WaitForAsync(new LocatorWaitForOptions
        {
            State = WaitForSelectorState.Detached
        });
    }

    public static async Task Main()
    {
        // These can be adjusted depending on available data in the demo
        const string PrimaryModelSearch = "Macbook";
        const string PrimaryModelLabel  = "Macbook Pro 13";
        const string BackupModelSearch  = "iMac";
        const string BackupModelLabel   = "Desktops - Apple iMac Pro";
        const string AssetStatus        = "Ready to Deploy";
        const string CheckoutUser       = "admin";

        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = false
        });

        var page = await browser.NewPageAsync();

        // --- Login ---
        await page.GotoAsync("https://demo.snipeitapp.com/login");
        await page.GetByPlaceholder("Username").FillAsync("admin");
        await page.GetByPlaceholder("Password").FillAsync("password");
        await page.GetByRole(AriaRole.Button, new() { Name = "Login" }).ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        Console.WriteLine("Logged in successfully");

        // --- Navigate to Create Asset ---
        await page.GotoAsync("https://demo.snipeitapp.com/hardware/create");
        string assetTag = "";

        var assetTagField = page.Locator("input#asset_tag, input[name='asset_tag']");
        if (await assetTagField.CountAsync() > 0)
        {
            assetTag = (await assetTagField.First.InputValueAsync()).Trim();
        }

        // --- Choose Model ---
        try
        {
            await PickFromSelect2Async(page, "select2-model_select_id-container", PrimaryModelSearch, PrimaryModelLabel);
        }
        catch
        {
            await PickFromSelect2Async(page, "select2-model_select_id-container", BackupModelSearch, BackupModelLabel);
        }

        // --- Choose Status ---
        await PickFromSelect2Async(page, "select2-status_select_id-container", AssetStatus, AssetStatus);

        // --- Assign User ---
        await PickFromSelect2Async(page, "select2-assigned_user_select-container", CheckoutUser, CheckoutUser);

        // --- Add a Note ---
        var notesField = page.Locator("textarea[name='notes'], textarea#notes");
        if (await notesField.CountAsync() > 0)
        {
            await notesField.FillAsync("Automated entry via Playwright script.");
        }

        // --- Save Asset ---
        await page.ClickAsync("#submit_button");
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        Console.WriteLine("Asset saved");

        // --- Verify in List ---
        await page.GotoAsync("https://demo.snipeitapp.com/hardware");
        var searchBox = page.Locator("input[type='search']");
        await searchBox.FillAsync(string.IsNullOrWhiteSpace(assetTag) ? PrimaryModelLabel : assetTag);
        await page.WaitForTimeoutAsync(1000);

        // Open first result
        await page.Locator("table tbody tr td a[href*='/hardware/']").First.ClickAsync();
        await page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        Console.WriteLine("Asset details opened");

        // --- Open History Tab ---
        var historyLink = await page.QuerySelectorAsync("a[href*='tab=history'], a[href$='#tab_history']");
        if (historyLink is not null)
        {
            await historyLink.ClickAsync();
        }
        else
        {
            await page.GetByText("History", new() { Exact = true }).ClickAsync();
        }

        await page.WaitForSelectorAsync(".timeline, #history");
        Console.WriteLine("History tab displayed");

        Console.WriteLine("Automation complete");
        await browser.CloseAsync();
    }
}
