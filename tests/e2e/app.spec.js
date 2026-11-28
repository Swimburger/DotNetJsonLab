import { expect,test } from "@playwright/test";

test("compares real System.Text.Json profiles and generates C#",async({page})=>{
  await page.goto("/");
  await expect(page.getByRole("button",{name:"Run JSON"})).toBeVisible({timeout:60_000});
  await expect(page.getByRole("heading",{name:"Test JSON"})).toBeVisible();
  await expect(page.getByText(".NET JSON Tester",{exact:true})).toHaveCount(1);
  await page.getByRole("button",{name:"Run JSON"}).click();
  await expect(page.getByRole("heading",{name:"Profile comparison"})).toBeFocused();
  await expect(page.locator(".comparison-card")).toHaveCount(3);
  await page.getByText("C# for these settings",{exact:true}).click();
  await expect(page.getByRole("heading",{name:"Complete example"})).toBeVisible();
  await expect(page.locator(".code-section")).toContainText("JsonStringEnumConverter");
  await expect(page.getByRole("table",{name:"Before and after structural differences"})).toBeVisible();
});

test("shows JsonException path line and byte diagnostics",async({page})=>{
  await page.goto("/");
  await expect(page.getByRole("button",{name:"Run JSON"})).toBeVisible({timeout:60_000});
  await page.getByLabel("Curated experiment").selectOption("strict-unmapped");
  await page.getByRole("button",{name:"Run JSON"}).click();
  await expect(page.getByRole("textbox",{name:"JSON payload"})).toBeFocused();
  await expect(page.locator("#payload-error")).toContainText("Path");
  await expect(page.locator("#payload-error")).toContainText("rank");
  await expect(page.locator(".comparison-card.selected")).toContainText("Rejected");
});

test("reads comments trailing commas and quoted numbers",async({page})=>{
  await page.goto("/");
  await expect(page.getByRole("button",{name:"Run JSON"})).toBeVisible({timeout:60_000});
  await page.getByLabel("Curated experiment").selectOption("comments-trailing");
  await page.getByRole("button",{name:"Run JSON"}).click();
  await expect(page.locator(".comparison-card.selected")).toContainText("Accepted");
  await expect(page.locator(".output-card").first()).toContainText("new-checkout");
  await page.getByLabel("Curated experiment").selectOption("numbers-as-text");
  await page.getByRole("button",{name:"Run JSON"}).click();
  await expect(page.locator(".comparison-card.selected")).toContainText("Accepted");
});

test("remains usable on a narrow touch layout",async({page})=>{
  await page.setViewportSize({width:375,height:812});await page.goto("/");
  const run=page.getByRole("button",{name:"Run JSON"});await expect(run).toBeVisible({timeout:60_000});
  expect(await page.evaluate(()=>document.documentElement.scrollWidth)).toBeLessThanOrEqual(375);
  expect(await run.evaluate(el=>el.getBoundingClientRect().height)).toBeGreaterThanOrEqual(44);
  await expect(page.getByText("System.Text.Json defaults worth remembering",{exact:true})).toBeVisible();
});

test("serves security headers SPA fallback and framework assets",async({page,request})=>{
  const root=await request.get("/");expect(root.status()).toBe(200);expect(root.headers()["x-content-type-options"]).toBe("nosniff");expect(root.headers()["content-security-policy"]).toContain("frame-ancestors 'none'");
  expect((await request.get("/docs/example",{headers:{Accept:"text/html"}})).status()).toBe(200);
  await page.goto("/");await expect(page.getByRole("button",{name:"Run JSON"})).toBeVisible({timeout:60_000});
  const frameworkUrl=await page.evaluate(()=>performance.getEntriesByType("resource").map(x=>x.name).find(url=>/\/_framework\/.*\.(wasm|dll)$/.test(url)));
  expect(frameworkUrl).toBeTruthy();const framework=await request.get(frameworkUrl);expect(framework.status()).toBe(200);expect(framework.headers()["cache-control"]).toContain("immutable");
});
