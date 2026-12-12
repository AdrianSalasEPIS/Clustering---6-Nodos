<?php
require_once("config.inc"); require_once("functions.inc"); require_once("util.inc"); require_once("auth.inc"); require_once("filter.inc");
global $config; $config = parse_config(true);
function r($if,$desc,$proto,$src,$dst,$port='',$type='pass',$log=false){ static $n=1700000000; $n++;
 $x=['id'=>'','tracker'=>(string)$n,'type'=>$type,'interface'=>$if,'ipprotocol'=>'inet','tag'=>'','tagged'=>'','max'=>'','max-src-nodes'=>'','max-src-conn'=>'','max-src-states'=>'','statetimeout'=>'','statetype'=>'keep state','os'=>''];
 if($proto!='any') $x['protocol']=$proto;
 $x['source']=$src; $x['destination']=$dst; if($port) $x['destination']['port']=$port; if($log) $x['log']=''; $x['descr']=$desc;
 $x['created']=['time'=>(string)time(),'username'=>'montaje']; return $x; }
$A=fn($a)=>['address'=>$a]; $N=fn($a)=>['network'=>$a];
config_set_path('system/hostname','FW-MUNI'); config_set_path('system/domain','muni.local'); config_set_path('system/timezone','America/Lima');
config_set_path('system/dnsserver',['1.1.1.1','8.8.8.8']); config_del_path('system/dnsallowoverride');
config_set_path('system/ssh',['enable'=>'enabled','sshdkeyonly'=>'enabled']);
config_del_path('wizard');
config_set_path('interfaces',[
 'wan'=>['enable'=>'','if'=>'hn0','descr'=>'WAN','ipaddr'=>'192.168.250.2','subnet'=>'24','gateway'=>'WANGW','spoofmac'=>''],
 'lan'=>['enable'=>'','if'=>'hn3','descr'=>'GESTION','ipaddr'=>'172.30.50.1','subnet'=>'24','spoofmac'=>''],
 'opt1'=>['enable'=>'','if'=>'hn1','descr'=>'SERVIDORES','ipaddr'=>'172.30.10.1','subnet'=>'24','spoofmac'=>''],
 'opt2'=>['enable'=>'','if'=>'hn2','descr'=>'USUARIOS','ipaddr'=>'172.30.20.1','subnet'=>'23','spoofmac'=>''],
 'opt3'=>['enable'=>'','if'=>'hn4','descr'=>'IMPRESORAS','ipaddr'=>'172.30.60.1','subnet'=>'24','spoofmac'=>'']]);
config_set_path('gateways',['gateway_item'=>[['interface'=>'wan','gateway'=>'192.168.250.1','name'=>'WANGW','weight'=>'1','ipprotocol'=>'inet','descr'=>'Salida a Internet']],'defaultgw4'=>'WANGW','defaultgw6'=>'']);
config_set_path('dhcpd',[]); config_set_path('dhcpdv6',[]);
config_set_path('dhcrelay',['enable'=>'','interface'=>'opt2,opt3','server'=>'172.30.10.25','carpstatusvip'=>'none']);
config_set_path('aliases',['alias'=>[
 ['name'=>'WEB_MUNI','type'=>'host','address'=>'172.30.10.22 172.30.10.24','descr'=>'Tramite e Intranet','detail'=>'tramite||intranet'],
 ['name'=>'SRC_IMPRESION','type'=>'host','address'=>'172.30.10.26 172.30.10.16 172.30.10.11 172.30.10.12','descr'=>'IMPRESION y sus nodos','detail'=>'rol||NODO6||NODO1||NODO2'],
 ['name'=>'REDES_INTERNAS','type'=>'network','address'=>'172.30.0.0/16 192.168.250.0/24','descr'=>'Redes propias','detail'=>'muni||wan'],
 ['name'=>'REDES_RESTRINGIDAS','type'=>'network','address'=>'172.30.30.0/24 172.30.40.0/24 172.30.50.0/24 172.30.60.0/24','descr'=>'VLAN 30 40 50 60','detail'=>'30||40||50||60'],
 ['name'=>'P_WEB','type'=>'port','address'=>'80 443','descr'=>'HTTP y HTTPS','detail'=>'http||https'],
 ['name'=>'P_AD','type'=>'port','address'=>'53 88 135 389 445 49152:65535','descr'=>'Dominio','detail'=>'dns||kerberos||rpc||ldap||smb||rpc'],
 ['name'=>'P_SMBRPC','type'=>'port','address'=>'135 445 49152:65535','descr'=>'Cola de impresion','detail'=>'rpc||smb||rpc'],
 ['name'=>'P_IMPR','type'=>'port','address'=>'9100 515 631','descr'=>'Impresoras','detail'=>'raw||lpd||ipp'],
 ['name'=>'P_VPNADM','type'=>'port','address'=>'3389 443','descr'=>'Administracion','detail'=>'rdp||https']]]);
$inet=['address'=>'REDES_INTERNAS','not'=>''];
config_set_path('filter',['rule'=>[
 r('opt2','R1 Usuarios a ARCHIVOS','tcp',$N('opt2'),$A('172.30.10.21'),'445'),
 r('opt2','R2 Usuarios a tramite e intranet','tcp',$N('opt2'),$A('WEB_MUNI'),'P_WEB'),
 r('opt2','R3 Usuarios a SRV-DC','tcp/udp',$N('opt2'),$A('172.30.10.10'),'P_AD'),
 r('opt2','R4 DHCP usuarios','udp',$N('opt2'),$A('172.30.10.25'),'67-68'),
 r('opt2','R5a Usuarios a cola IMPRESION','tcp',$N('opt2'),$A('172.30.10.26'),'P_SMBRPC'),
 r('opt2','R9 Usuarios a VLAN 30 40 50 60','any',$N('opt2'),$A('REDES_RESTRINGIDAS'),'','block',true),
 r('opt2','R8 Usuarios a Internet','tcp',$N('opt2'),$inet,'P_WEB'),
 r('opt2','R11 Denegar el resto','any',['any'=>''],['any'=>''],'','block',true),
 r('opt3','R4 DHCP impresoras','udp',$N('opt3'),$A('172.30.10.25'),'67-68'),
 r('opt3','R11 Denegar el resto','any',['any'=>''],['any'=>''],'','block',true),
 r('opt1','R5 IMPRESION a impresoras','tcp',$A('SRC_IMPRESION'),$N('opt3'),'P_IMPR'),
 r('opt1','R10 SRV-DC DNS externo','tcp/udp',$A('172.30.10.10'),$inet,'53'),
 r('opt1','R10 SRV-DC hora NTP','udp',$A('172.30.10.10'),$inet,'123'),
 r('opt1','R10 Servidores a Internet','tcp',$N('opt1'),$inet,'P_WEB'),
 r('opt1','R11 Denegar el resto','any',['any'=>''],['any'=>''],'','block',true),
 r('lan','R7 Gestion a servidores','any',$N('lan'),$N('opt1')),
 r('lan','R7 Gestion a impresoras','any',$N('lan'),$N('opt3')),
 r('lan','Gestion a consola pfSense','tcp',$N('lan'),$N('lanip'),'443'),
 r('lan','R11 Denegar el resto','any',['any'=>''],['any'=>''],'','block',true)]]);
config_set_path('nat',['outbound'=>['mode'=>'automatic']]);
config_set_path('syslog',array_merge(config_get_path('syslog',[]),['enable'=>'','remoteserver'=>'172.30.10.10','sourceip'=>'opt1','ipproto'=>'ipv4','logall'=>'','nentries'=>'500']));
foreach(config_get_path('system/user',[]) as $i=>$u){ if($u['name']=='admin'){ $u['authorizedkeys']=base64_encode('@@PUB@@'); $u['bcrypt-hash']=password_hash('@@PW@@',PASSWORD_BCRYPT); unset($u['sha512-hash']); config_set_path("system/user/$i",$u); } }
write_config('Configuracion inicial Municipalidad X'); echo "CONFIG OK\n";
