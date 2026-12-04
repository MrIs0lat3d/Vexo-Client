const assert=require('node:assert/strict');
const core=require('@xmcl/core'), installer=require('@xmcl/installer');
for(const [mod,names] of [[core,['launch','Version']],[installer,['install','installDependencies','installForge','installNeoForged']]])for(const name of names)assert.ok(mod[name], 'Missing launcher API: '+name);
assert.equal(typeof core.Version.parse,'function');
console.log('Minecraft launcher dependencies loaded successfully.');
