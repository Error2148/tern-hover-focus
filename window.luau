if tern.runtime.os ~= "windows" then return end

-- Keep the running executable out of the package: Windows locks it, and
-- writing into the watched plugin directory would trigger another reload.
local source = "HoverFocus.cs"
local key = tern.sha256(tern.fs.read(source)):sub(1, 16)
local helper = tern.plugin.data .. "\\HoverFocus-" .. key .. ".exe"
local child

local function report(cx, message, detail)
	tern.log.error("Hover Focus:", message, detail)
	if cx then cx:toast("error", "Hover Focus: " .. message, detail) end
end

local function start()
	child = tern.process.spawn({ helper }, {
		-- Windows locks a running process's working directory during upgrades.
		cwd = tern.plugin.data,
		exit = function(result, cx)
			child = nil
			if result.status ~= 0 then
				report(cx, "窗口助手已退出", result.stderr)
			end
		end,
	})
end

tern.on("unload", function()
	if child then child:close_stdin() end
end)

-- Runs on every load, including reloads that don't fire window_start.
if tern.fs.exists(helper) then
	start()
else
	local csc = tern.getenv("SystemRoot") .. "\\Microsoft.NET\\Framework64\\v4.0.30319\\csc.exe"
	if not tern.fs.exists(csc) then
		error("Hover Focus: 未找到 .NET Framework 编译器 " .. csc)
	end
	tern.process.run({ csc, "/nologo", "/target:winexe", "/optimize+", "/out:" .. helper, source },
		function(result, cx)
			if result.status ~= 0 then
				report(cx, "无法编译窗口助手", result.stdout .. result.stderr)
				return
			end
			start()
		end)
end
