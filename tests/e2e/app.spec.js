import { expect,test } from "@playwright/test";

test("compares real System.Text.Json profiles and generates C#",async({page})=>{
  await page.goto("/");
  await expect(page.getByRole("button",{name:"Run JSON"})).toBeVisible({timeout:60_000});
  await expect(page.getByRole("heading",{name:"Test JSON"})).toBeVisible();
  await expect(page.getByText(".NET JSON Tester",{exact:true})).toHaveCount(1);
  await page.getByRole("button",{name:"Run JSON"}).click();
  await expect(page.getByRole("heading",{name:"Profile comparison"})).toBeFocused();
  await expect(page.locator(".profile-table tbody tr")).toHaveCount(3);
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
  await expect(page.locator(".profile-table tr.selected")).toContainText("Rejected");
});

test("reads comments trailing commas and quoted numbers",async({page})=>{
  await page.goto("/");
  await expect(page.getByRole("button",{name:"Run JSON"})).toBeVisible({timeout:60_000});
  await page.getByLabel("Curated experiment").selectOption("comments-trailing");
  await page.getByRole("button",{name:"Run JSON"}).click();
  await expect(page.locator(".profile-table tr.selected")).toContainText("Accepted");
  await expect(page.locator(".output-card").first()).toContainText("new-checkout");
  await page.getByLabel("Curated experiment").selectOption("numbers-as-text");
  await page.getByRole("button",{name:"Run JSON"}).click();
  await expect(page.locator(".profile-table tr.selected")).toContainText("Accepted");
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
  expect(frameworkUrl).toBeTruthy();const framework=await request.get(frameworkUrl);expect(framework.status()).toBe(200);expect(framework.headers()["cache-control"]).toContain("must-revalidate");
});

test("shares state in a private fragment and restores it",async({page,context})=>{
  await context.grantPermissions(["clipboard-read","clipboard-write"]);
  await page.goto("/");await expect(page.getByRole("button",{name:/Run JSON/})).toBeVisible({timeout:60_000});
  const payload=page.getByRole("textbox",{name:"JSON payload"});
  await payload.fill('{"FirstName":"Shared","LastName":"Payload","Status":0}');
  await page.getByRole("button",{name:"Copy link"}).click();
  await expect(page.getByRole("status")).toContainText("Share link copied");
  const shared=await page.evaluate(()=>navigator.clipboard.readText());expect(shared).toContain("#state=");expect(new URL(shared).search).toBe("");
  await page.goto(shared);await expect(payload).toHaveValue(/Shared/);
});

test("runs by keyboard and persistence is opt in and erasable",async({page})=>{
  await page.goto("/");const run=page.getByRole("button",{name:/Run JSON/});await expect(run).toBeVisible({timeout:60_000});
  const payload=page.getByRole("textbox",{name:"JSON payload"});await payload.fill('{"FirstName":"Saved","LastName":"Work","Status":0}');
  await page.getByLabel("Remember this work on this device").check();
  await payload.press(process.platform==="darwin"?"Meta+Enter":"Control+Enter");await expect(page.getByRole("heading",{name:"Profile comparison"})).toBeFocused();
  await page.reload();await expect(payload).toHaveValue(/Saved/);await page.getByRole("button",{name:"Forget saved work"}).click();await page.reload();await expect(page.getByLabel("Remember this work on this device")).not.toBeChecked();
});

test("shows character diagnostics and preserves reference cycles",async({page})=>{
  await page.goto("/");const run=page.getByRole("button",{name:/Run JSON/});await expect(run).toBeVisible({timeout:60_000});
  await page.getByLabel("Curated experiment").selectOption("invalid-syntax");await run.click();await expect(page.locator("#payload-error")).toContainText("character");
  await page.getByLabel("Curated experiment").selectOption("reference-cycle");await run.click();await expect(page.locator(".profile-table tr.selected")).toContainText("Accepted");await expect(page.locator(".output-card").first()).toContainText("$ref");
});

test("keeps the shared Swimburger shell tokens",async({page})=>{
  await page.goto("/");await expect(page.getByRole("button",{name:/Run JSON/})).toBeVisible({timeout:60_000});
  const tokens=await page.evaluate(()=>{const style=getComputedStyle(document.documentElement);return{darkest:style.getPropertyValue("--brand-darkest").trim(),mid:style.getPropertyValue("--brand-mid").trim(),width:getComputedStyle(document.querySelector(".lab")).width}});
  expect(tokens.darkest).toBe("#4a0636");expect(tokens.mid).toBe("#a02c56");expect(Number.parseFloat(tokens.width)).toBeLessThanOrEqual(1024);
});
