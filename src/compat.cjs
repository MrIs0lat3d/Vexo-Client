const {execFile}=require('node:child_process'),{promisify}=require('node:util');
const exec=promisify(execFile);
const MIN='1.13',MAX='26.3';
function versionTuple(v){return /^\d+\.\d+(?:\.\d+)?$/.test(v)?v.split('.').map(Number):null;}
function compare(a,b){const x=versionTuple(a),y=versionTuple(b);if(!x||!y)throw Error('Unsupported version identifier');for(let i=0;i<3;i++){const d=(x[i]||0)-(y[i]||0);if(d)return Math.sign(d);}return 0;}
function inRange(v){return !!versionTuple(v)&&compare(v,MIN)>=0&&compare(v,MAX)<=0;}
function loaderAllowed(v,loader){if(!inRange(v))return false;if(loader==='vanilla'||loader==='forge')return true;if(loader==='fabric')return compare(v,'1.14')>=0;if(loader==='quilt')return compare(v,'1.14')>=0;if(loader==='neoforge')return compare(v,'1.20.2')>=0;return false;}
function moduleFile(v,loader){if(v==='1.20.1'&&loader==='fabric')return 'vexo-fabric-1.20.1.jar';if(v==='1.21.1'&&loader==='fabric')return 'vexo-ingame-1.21.1.jar';if(v==='1.21.1'&&loader==='forge')return 'vexo-forge-1.21.1.jar';return null;}
function javaMajor(text){const match=String(text).match(/version\s+"(?:1\.)?(\d+)/);return match?Number(match[1]):null;}
async function checkJava(executable,required){let result;try{result=await exec(executable,['-version'],{timeout:10000,windowsHide:true,maxBuffer:16384});}catch{throw Error('Java could not start. Configure Java in Settings.');}const major=javaMajor(result.stderr+'\n'+result.stdout);if(!major)throw Error('Could not determine Java version.');if(required&&major!==required)throw Error('Minecraft requires Java '+required+' for this version; selected Java is '+major+'. Set the matching java.exe in Settings.');return major;}
module.exports={MIN,MAX,compare,inRange,loaderAllowed,moduleFile,javaMajor,checkJava};